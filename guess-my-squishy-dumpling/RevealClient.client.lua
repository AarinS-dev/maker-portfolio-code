local Players = game:GetService("Players")
local TweenService = game:GetService("TweenService")
local RS = game:GetService("ReplicatedStorage")
local player = Players.LocalPlayer
local camera = workspace.CurrentCamera

local Settings = require(RS:WaitForChild("GameSettings"))
local SoundConfig = require(RS:WaitForChild("SoundConfig"))
local Remotes = RS:WaitForChild("Remotes")
local TileRevealStart = Remotes:WaitForChild("TileRevealStart")
local revealBusy = false

-- Tile cycle sounds
local SoundService = game:GetService("SoundService")
local tileHighlightSound = Instance.new("Sound")
tileHighlightSound.SoundId = SoundConfig.TILE_HIGHLIGHT
tileHighlightSound.Volume = SoundConfig.TILE_HIGHLIGHT_VOLUME
tileHighlightSound.Parent = SoundService

local tileSelectedSound = Instance.new("Sound")
tileSelectedSound.SoundId = SoundConfig.TILE_SELECTED
tileSelectedSound.Volume = SoundConfig.TILE_SELECTED_VOLUME
tileSelectedSound.Parent = SoundService

-- Move camera to bird's eye view above a board
local function moveCameraAboveBoardOld(boardPart)
    camera.CameraType = Enum.CameraType.Scriptable
    local boardPos = boardPart.Position
    local camPos = boardPos + Vector3.new(0, 8, 0)
    local targetCF = CFrame.lookAt(camPos, boardPos) * CFrame.Angles(0, 0, math.rad(90))
    local tween = TweenService:Create(camera,
        TweenInfo.new(Settings.REVEAL_CAMERA_TWEEN, Enum.EasingStyle.Quad, Enum.EasingDirection.InOut),
        { CFrame = targetCF })
    tween:Play()
    tween.Completed:Wait()
end

local function moveCameraAboveBoard(boardPart)
	camera.CameraType = Enum.CameraType.Scriptable

	local tableModel = boardPart.Parent
	local tableTop = tableModel and tableModel:FindFirstChild("TableTop")

	local boardPos = boardPart.Position
	local camPos = boardPos + Vector3.new(0, 8, 0)

	-- Use the table's own facing as the "up" reference for the top-down shot,
	-- so the frame rotates with the table instead of using a fixed world default.
	local tableForward = tableTop and tableTop.CFrame.LookVector or Vector3.new(0, 0, -1)
	tableForward = Vector3.new(tableForward.X, 0, tableForward.Z)
	if tableForward.Magnitude < 0.001 then
		tableForward = Vector3.new(0, 0, -1)
	end
	tableForward = tableForward.Unit

	local targetCF = CFrame.lookAt(camPos, boardPos, -tableForward) * CFrame.Angles(0, 0, math.rad(180))

	local tween = TweenService:Create(camera,
		TweenInfo.new(Settings.REVEAL_CAMERA_TWEEN, Enum.EasingStyle.Quad, Enum.EasingDirection.InOut),
		{ CFrame = targetCF })
	tween:Play()
	tween.Completed:Wait()
end

-- Flash a tile grey briefly
local function flashTile(tilePart, color, duration)
    local gui = tilePart:FindFirstChildWhichIsA("SurfaceGui")
    if not gui then return end
    -- Flash the part color
    local origColor = tilePart.Color
    tilePart.Color = color
    task.wait(duration)
    tilePart.Color = origColor
end

-- Run the random tile flashing selection visual
local function runFlashingAnimation(gridModel, targetTile)
    local tiles = {}
    for _, part in ipairs(gridModel:GetChildren()) do
        if part:IsA("BasePart") and part.Transparency < 0.5 then
            table.insert(tiles, part)
        end
    end

    local flashColor = Settings.TILE_FLASH_COLOR
    local totalDuration = Settings.TILE_FLASH_DURATION
    local flashCount = Settings.TILE_FLASH_COUNT

    -- Clean up any stale overlays from previous rounds
    for _, part in ipairs(gridModel:GetChildren()) do
        if part:IsA("BasePart") then
            local gui = part:FindFirstChildWhichIsA("SurfaceGui")
            if gui then
                local stale = gui:FindFirstChild("FlashOverlay")
                if stale then stale:Destroy() end
                local stale2 = gui:FindFirstChild("WhiteOverlay")
                if stale2 then stale2:Destroy() end
            end
        end
    end

    -- Flash random tiles using SurfaceGui overlays (no Neon glow).
    -- When the board is already fully revealed for this player (e.g. they used the Reveal
    -- Board boost, so every tile is transparent), there are no tiles to flash visually --
    -- but we still play the sounds so the player hears the opponent's picks happening
    -- instead of staring at the board in silence.
    local hasVisibleTiles = #tiles > 0
    for i = 1, flashCount do
        local t = i / flashCount
        local delay = 0.02 + (t * t * 0.04)

        task.spawn(function()
            local s = tileHighlightSound:Clone()
            s.Parent = SoundService
            s:Play()
            s.Ended:Once(function() s:Destroy() end)
        end)

        if hasVisibleTiles then
            local randomTile = tiles[math.random(1, #tiles)]
            task.spawn(function()
                local gui = randomTile:FindFirstChildWhichIsA("SurfaceGui")
                if gui then
                    local overlay = Instance.new("Frame")
                    overlay.Name = "FlashOverlay"
                    overlay.Size = UDim2.fromScale(1, 1)
                    overlay.BackgroundColor3 = flashColor
                    overlay.BackgroundTransparency = 0
                    overlay.ZIndex = 10
                    overlay.Parent = gui
                    task.wait(delay)
                    overlay:Destroy()
                end
            end)
        end

        task.wait(delay)
    end

    -- Final selected sound always plays. Only draw the white selection overlay when the
    -- tile is still covered; on an already-revealed board it would just flash a white
    -- square over the visible character image.
    tileSelectedSound:Play()
    if hasVisibleTiles then
        local targetGui = targetTile:FindFirstChildWhichIsA("SurfaceGui")
        if targetGui then
            local whiteOverlay = Instance.new("Frame")
            whiteOverlay.Name = "WhiteOverlay"
            whiteOverlay.Size = UDim2.fromScale(1, 1)
            whiteOverlay.BackgroundColor3 = Settings.TILE_SELECTED_COLOR
            whiteOverlay.BackgroundTransparency = 0
            whiteOverlay.ZIndex = 10
            whiteOverlay.Parent = targetGui
        end
    end
    task.wait(0.25)end

-- Horizontal flip/shrink animation on the cover icon
local function runFlipAnimation(tilePart)
    local gui = tilePart:FindFirstChildWhichIsA("SurfaceGui")
    if not gui then return end

    -- Find the white overlay (from the flash animation)
    local overlay = gui:FindFirstChild("WhiteOverlay")
    if not overlay then return end

    -- Center the overlay for the shrink
    overlay.AnchorPoint = Vector2.new(0.5, 0.5)
    overlay.Position = UDim2.fromScale(0.5, 0.5)

    -- Shrink X to 0 (horizontal flip illusion)
    local flipTween = TweenService:Create(overlay,
        TweenInfo.new(Settings.TILE_FLIP_DURATION, Enum.EasingStyle.Quad, Enum.EasingDirection.In),
        { Size = UDim2.new(0, 0, 1, 0) })
    flipTween:Play()
    flipTween.Completed:Wait()

    -- Remove overlay
    overlay:Destroy()

    -- Hide cover icon
    for _, child in ipairs(gui:GetChildren()) do
        if child:IsA("ImageLabel") and child.Name ~= "CharacterImage" then
            child.Visible = false
        end
    end

    -- Hide the '?' cover decal on the part. It's a Decal (not inside the SurfaceGui),
    -- and leaving it on a now-transparent part makes it z-fight with the character
    -- image on the same face, so it flickers back into view at certain camera angles.
    for _, d in ipairs(tilePart:GetChildren()) do
        if d:IsA("Decal") then d.Transparency = 1 end
    end

    -- Make tile transparent so board shows through
    tilePart.Transparency = 1

    -- Show character image
    local charImg = gui:FindFirstChild("CharacterImage")
    if charImg then
        charImg.Visible = true
    end
end

TileRevealStart.OnClientEvent:Connect(function(data)
    if revealBusy then return end
    revealBusy = true
    local tableIndex = data.tableIndex
    local targetBoardName = data.targetBoardName
    local tileRow = data.tileRow
    local tileCol = data.tileCol

    -- Find the table model and board
    local tableModel = workspace:WaitForChild("DuelTables"):FindFirstChild("Table_" .. tableIndex)
    if not tableModel then return end
    local board = tableModel:FindFirstChild(targetBoardName)
    local grid = tableModel:FindFirstChild(targetBoardName .. "Grid")
    if not board or not grid then return end

    -- Find the target tile
    local targetTile = grid:FindFirstChild("Tile_" .. tileRow .. "_" .. tileCol)
    if not targetTile then return end

    -- Move camera above board
    moveCameraAboveBoard(board)
    task.wait(Settings.REVEAL_PRE_DELAY)

    -- Run flashing animation
    runFlashingAnimation(grid, targetTile)

    -- Run flip animation
    runFlipAnimation(targetTile)

    task.wait(Settings.REVEAL_POST_DELAY)
    revealBusy = false
end)
