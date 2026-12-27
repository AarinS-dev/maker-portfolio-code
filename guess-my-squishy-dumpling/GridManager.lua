local AssetService = game:GetService("AssetService")

local GridManager = {}

-- Cache of image sizes, keyed by imageId. Populated purely at runtime by measureImageSize --
-- each image is measured at most once per server, then served from here. NOTHING is hardcoded,
-- so this template works with any images: swap the ids in GameModeModule and their sizes are
-- discovered automatically. prewarmImageSizes (called at server start) fills this in advance
-- so matches read from cache instead of measuring mid-gameplay.
local imageSizeCache = {}

-- Measure an image's true pixel size via a throwaway EditableImage. Retries with backoff,
-- because CreateEditableImageAsync is rate-limited and can fail/throttle transiently --
-- especially on a busy live server. Returns a Vector2 on success, or nil if every attempt
-- failed (invalid/moderated asset, no access, or persistent throttling).
local function measureImageSize(imageId)
    for attempt = 1, 5 do
        local success, size = pcall(function()
            local editableImage = AssetService:CreateEditableImageAsync(Content.fromUri(imageId))
            local s = editableImage.Size
            editableImage:Destroy()
            return s
        end)
        if success and size and size.X > 0 and size.Y > 0 then
            return size
        end
        task.wait(math.min(0.25 * attempt, 1)) -- backoff, capped at 1s
    end
    return nil
end

-- Assign row/col to each tile based on position
-- Returns a sorted 2D array of tiles and stores attributes on each part
function GridManager.assignTilePositions(gridModel, gridSize, referenceCFrame)
	local tiles = {}
	for _, part in ipairs(gridModel:GetChildren()) do
		if part:IsA("BasePart") then
			table.insert(tiles, part)
		end
	end

	-- If no reference given, fall back to world-space (old behavior).
	local toLocal = referenceCFrame and referenceCFrame:Inverse() or CFrame.new()

	table.sort(tiles, function(a, b)
		local aLocal = toLocal * a.Position
		local bLocal = toLocal * b.Position
		if math.abs(aLocal.Z - bLocal.Z) > 0.01 then
			return aLocal.Z < bLocal.Z
		end
		return aLocal.X < bLocal.X
	end)

	local tileMap = {}
	for i, part in ipairs(tiles) do
		local row = math.floor((i - 1) / gridSize)
		local col = (i - 1) % gridSize
		part:SetAttribute("GridRow", row)
		part:SetAttribute("GridCol", col)
		part:SetAttribute("Revealed", false)
		part.Name = "Tile_" .. row .. "_" .. col

		if not tileMap[row] then tileMap[row] = {} end
		tileMap[row][col] = part
	end

	return tileMap
end

-- Resolve an image's true pixel size at runtime -- works with ANY image, nothing hardcoded.
-- Cache-first, then measure (with retries) and cache the result. With prewarm running at
-- server start, this is essentially always a cache hit by the time a match builds a board.
--
-- Returns nil when the image genuinely can't be measured (invalid/moderated/no access, or
-- sustained throttling). Callers MUST treat nil as "size unknown -- don't render yet" and
-- must NEVER substitute a guessed size. Guessing is exactly what broke this before: a fixed
-- 512x512 fallback mis-cropped every non-512 board (small images crammed into the top-left
-- corner, large images zoomed into their top-left quarter). The board-setup call site already
-- guards on a truthy size, so nil simply defers the image layer (tiles show covers) and it
-- self-heals on a later build once the size resolves -- never a corrupt render.
function GridManager.getImageSize(imageId)
    local cached = imageSizeCache[imageId]
    if cached then
        return cached
    end
    local size = measureImageSize(imageId)
    if size then
        imageSizeCache[imageId] = size
        return size
    end
    warn(("GridManager.getImageSize: could not measure %s (rate-limited or inaccessible). Its board will show covers until the size resolves; no size is guessed, to avoid mis-cropping."):format(tostring(imageId)))
    return nil
end

-- Pre-measure a list of image ids once at server start (call from your server bootstrap).
-- Warms the cache so matches read sizes instantly instead of measuring mid-gameplay, and
-- spaces the calls out so the burst doesn't throttle itself. Any image that fails a round is
-- retried in later rounds (with backoff between rounds), so a transient throttle at boot
-- doesn't permanently leave an image unmeasured. Safe to call more than once; cached ids are
-- skipped. Images that still can't be measured after every round are warned about -- they're
-- almost always invalid, moderated, or not accessible to this experience.
function GridManager.prewarmImageSizes(imageIds)
    task.spawn(function()
        local pending = {}
        for _, imageId in ipairs(imageIds) do
            if imageId and not imageSizeCache[imageId] then
                pending[imageId] = true
            end
        end
        local MAX_ROUNDS = 5
        for round = 1, MAX_ROUNDS do
            local remaining = {}
            for imageId in pairs(pending) do
                table.insert(remaining, imageId)
            end
            if #remaining == 0 then break end
            for _, imageId in ipairs(remaining) do
                if not imageSizeCache[imageId] then
                    local size = measureImageSize(imageId)
                    if size then
                        imageSizeCache[imageId] = size
                        pending[imageId] = nil
                    end
                    task.wait(0.1)
                end
            end
            if next(pending) and round < MAX_ROUNDS then
                task.wait(round) -- back off before the next full round
            end
        end
        for imageId in pairs(pending) do
            warn(("GridManager.prewarmImageSizes: could not measure %s after %d rounds -- its board will show covers only. Check the asset id is valid and this experience has access to it."):format(tostring(imageId), MAX_ROUNDS))
        end
    end)
end

-- Calculate ImageRect values for a specific tile
function GridManager.getTileImageRect(row, col, gridSize, imageSize)
    local cellW = imageSize.X / gridSize
    local cellH = imageSize.Y / gridSize
    local offset = Vector2.new(col * cellW, row * cellH)
    local size = Vector2.new(cellW, cellH)
    return offset, size
end

-- Reveal a single tile (server-side: mark as revealed)
function GridManager.markRevealed(tileMap, row, col)
    if tileMap[row] and tileMap[row][col] then
        tileMap[row][col]:SetAttribute("Revealed", true)
        return true
    end
    return false
end

-- Generate a scrambled mapping: returns a table where
-- scrambleMap[row][col] = {sourceRow, sourceCol}
-- Each tile position maps to a different image region
function GridManager.generateScrambleMap(gridSize)
    local positions = {}
    for r = 0, gridSize - 1 do
        for c = 0, gridSize - 1 do
            table.insert(positions, {r, c})
        end
    end

    -- Fisher-Yates shuffle
    for i = #positions, 2, -1 do
        local j = math.random(1, i)
        positions[i], positions[j] = positions[j], positions[i]
    end

    local scrambleMap = {}
    local idx = 1
    for r = 0, gridSize - 1 do
        scrambleMap[r] = {}
        for c = 0, gridSize - 1 do
            scrambleMap[r][c] = positions[idx]
            idx = idx + 1
        end
    end

    return scrambleMap
end

-- Apply image to a single tile's SurfaceGui
-- Called on client side
function GridManager.applyImageToTile(tilePart, imageId, imageRect, imageRectSize)
    local gui = tilePart:FindFirstChildWhichIsA("SurfaceGui")
    if not gui then return end
    local img = gui:FindFirstChild("ImageLabel") or gui:FindFirstChildWhichIsA("ImageLabel")
    if not img then return end

    img.Image = imageId
    img.ImageRectOffset = imageRect
    img.ImageRectSize = imageRectSize
    img.ScaleType = Enum.ScaleType.Crop
end

-- Reset a tile back to cover icon
function GridManager.resetTileToCover(tilePart, coverIconId)
    local gui = tilePart:FindFirstChildWhichIsA("SurfaceGui")
    if not gui then return end
    local img = gui:FindFirstChild("ImageLabel") or gui:FindFirstChildWhichIsA("ImageLabel")
    if not img then return end

    img.Image = coverIconId
    img.ImageRectOffset = Vector2.zero
    img.ImageRectSize = Vector2.zero
    img.ScaleType = Enum.ScaleType.Fit
end

-- Stamp the data the CLIENT needs to build the character-image layer onto the grid
-- model itself. Previously this created a hidden ImageLabel plus 5 attributes on EVERY
-- tile (server-side), which replicated a burst of instances + attributes to all clients
-- whenever a board was set up. Now the per-tile layer is built locally by each client
-- (see GridManager.buildClientImageLayer + BoardImageClient), so the server only
-- replicates these few grid-level attributes (which also re-replicate via streaming).
function GridManager.setupBoardImage(gridModel, gridSize, imageId, imageSize, scrambleMap)
    -- NOTE: scrambleMap is not supported by the client builder (it isn't used in this
    -- game; the call site passes nil). If scrambling is ever needed, the per-tile source
    -- mapping would have to be serialized for the client to read.
    gridModel:SetAttribute("BoardImageId", imageId)
    gridModel:SetAttribute("BoardImageSizeX", imageSize.X)
    gridModel:SetAttribute("BoardImageSizeY", imageSize.Y)
    gridModel:SetAttribute("BoardGridSize", gridSize)
end

-- CLIENT-SIDE: build the hidden CharacterImage layer on every tile of a grid, using the
-- grid-level attributes set by setupBoardImage. Idempotent: skips tiles already built and
-- returns false if the grid's image attributes haven't replicated yet, so it's safe to
-- call repeatedly as tiles / attributes stream in.
function GridManager.buildClientImageLayer(gridModel)
    local imageId = gridModel:GetAttribute("BoardImageId")
    local gridSize = gridModel:GetAttribute("BoardGridSize")
    local sizeX = gridModel:GetAttribute("BoardImageSizeX")
    local sizeY = gridModel:GetAttribute("BoardImageSizeY")
    if not imageId or not gridSize or not sizeX or not sizeY then
        return false
    end
    local imageSize = Vector2.new(sizeX, sizeY)
    for _, part in ipairs(gridModel:GetChildren()) do
        if part:IsA("BasePart") then
            local row = part:GetAttribute("GridRow")
            local col = part:GetAttribute("GridCol")
            local gui = part:FindFirstChildWhichIsA("SurfaceGui")
            if row ~= nil and col ~= nil and gui and not gui:FindFirstChild("CharacterImage") then
                local rectOffset, rectSize = GridManager.getTileImageRect(row, col, gridSize, imageSize)
                local charImg = Instance.new("ImageLabel")
                charImg.Name = "CharacterImage"
                charImg.Image = imageId
                charImg.ImageRectOffset = rectOffset
                charImg.ImageRectSize = rectSize
                charImg.Size = UDim2.fromScale(1, 1)
                charImg.Position = UDim2.fromScale(0, 0)
                charImg.BackgroundTransparency = 1
                charImg.ScaleType = Enum.ScaleType.Stretch
                charImg.Visible = false
                charImg.ZIndex = 1
                charImg.Parent = gui

                -- Ensure cover icon is on top
                local coverIcon = gui:FindFirstChild("ImageLabel")
                if coverIcon and coverIcon ~= charImg then
                    coverIcon.ZIndex = 2
                end
            end
        end
    end
    return true
end

-- Pick an unrevealed tile, weighted toward the center of the grid.
-- `tiles` is a list as returned by getUnrevealedTiles (each entry has row/col/part).
-- `bias` controls the pull toward center: 0 = uniform random, higher = stronger.
-- A dead-center tile is weighted (1 + bias); a corner tile ~1; smooth in between.
function GridManager.pickCenterBiasedTile(tiles, gridSize, bias)
    if #tiles == 0 then return nil end
    bias = bias or 0
    -- No meaningful bias possible (or not wanted): fall back to uniform.
    if bias <= 0 or not gridSize or gridSize <= 1 then
        return tiles[math.random(1, #tiles)]
    end
    local center = (gridSize - 1) / 2
    -- Distance from center to a corner, used to normalize closeness to [0, 1].
    local maxDist = math.sqrt(center * center + center * center)
    if maxDist <= 0 then
        return tiles[math.random(1, #tiles)]
    end
    local weights = {}
    local total = 0
    for i, t in ipairs(tiles) do
        local dr = (t.row or 0) - center
        local dc = (t.col or 0) - center
        local dist = math.sqrt(dr * dr + dc * dc)
        local closeness = 1 - (dist / maxDist) -- 1 at center, 0 at a corner
        local w = 1 + bias * closeness
        weights[i] = w
        total = total + w
    end
    local r = math.random() * total
    local acc = 0
    for i, w in ipairs(weights) do
        acc = acc + w
        if r <= acc then
            return tiles[i]
        end
    end
    return tiles[#tiles] -- float-rounding fallback
end

-- Reveal a tile (server-side: mark attribute only, client handles visuals)
function GridManager.revealTile(tilePart)
    tilePart:SetAttribute("Revealed", true)
end

-- Get count of unrevealed tiles
function GridManager.getUnrevealedCount(gridModel)
    local count = 0
    for _, part in ipairs(gridModel:GetChildren()) do
        if part:IsA("BasePart") and not part:GetAttribute("Revealed") then
            count = count + 1
        end
    end
    return count
end

-- Get a list of unrevealed tile positions
function GridManager.getUnrevealedTiles(gridModel)
    local tiles = {}
    for _, part in ipairs(gridModel:GetChildren()) do
        if part:IsA("BasePart") and not part:GetAttribute("Revealed") then
            table.insert(tiles, {
                row = part:GetAttribute("GridRow"),
                col = part:GetAttribute("GridCol"),
                part = part,
            })
        end
    end
    return tiles
end

return GridManager
