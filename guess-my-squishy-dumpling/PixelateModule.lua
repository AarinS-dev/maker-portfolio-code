local AssetService = game:GetService("AssetService")

local PixelateModule = {}
local cache = {} -- key: imageId..blockSize -> EditableImage

function PixelateModule.pixelate(imageId, blockSize)
    blockSize = blockSize or 8
    local cacheKey = imageId .. "_" .. blockSize

    -- Return cached copy if available (clone it for independent display)
    if cache[cacheKey] then
        local ok, clone = pcall(function()
            return AssetService:CreateEditableImage({ Size = cache[cacheKey].Size })
        end)
        if ok and clone then
            clone:DrawImage(Vector2.zero, cache[cacheKey], Enum.ImageCombineType.Overwrite)
            return clone
        end
        warn("PixelateModule: Failed to clone cached image")
        return nil
    end

    local success, editableImage = pcall(function()
        return AssetService:CreateEditableImageAsync(Content.fromUri(imageId))
    end)

    if not success or not editableImage then
        warn("PixelateModule: Failed to load image " .. tostring(imageId))
        return nil
    end

    local imgSize = editableImage.Size
    local width = imgSize.X
    local height = imgSize.Y

    local pixelBuffer = editableImage:ReadPixelsBuffer(Vector2.zero, imgSize)

    for bx = 0, width - 1, blockSize do
        for by = 0, height - 1, blockSize do
            local bw = math.min(blockSize, width - bx)
            local bh = math.min(blockSize, height - by)
            local count = bw * bh

            local rSum, gSum, bSum, aSum = 0, 0, 0, 0
            for px = 0, bw - 1 do
                for py = 0, bh - 1 do
                    local idx = ((by + py) * width + (bx + px)) * 4
                    rSum = rSum + buffer.readu8(pixelBuffer, idx)
                    gSum = gSum + buffer.readu8(pixelBuffer, idx + 1)
                    bSum = bSum + buffer.readu8(pixelBuffer, idx + 2)
                    aSum = aSum + buffer.readu8(pixelBuffer, idx + 3)
                end
            end

            local rAvg = math.floor(rSum / count)
            local gAvg = math.floor(gSum / count)
            local bAvg = math.floor(bSum / count)
            local aAvg = math.floor(aSum / count)

            for px = 0, bw - 1 do
                for py = 0, bh - 1 do
                    local idx = ((by + py) * width + (bx + px)) * 4
                    buffer.writeu8(pixelBuffer, idx, rAvg)
                    buffer.writeu8(pixelBuffer, idx + 1, gAvg)
                    buffer.writeu8(pixelBuffer, idx + 2, bAvg)
                    buffer.writeu8(pixelBuffer, idx + 3, aAvg)
                end
            end
        end
    end

    editableImage:WritePixelsBuffer(Vector2.zero, imgSize, pixelBuffer)

    -- Cache the result
    cache[cacheKey] = editableImage

    -- Return a clone so each ImageLabel gets its own instance
    local clone = AssetService:CreateEditableImage({ Size = imgSize })
    clone:DrawImage(Vector2.zero, editableImage, Enum.ImageCombineType.Overwrite)
    return clone
end

function PixelateModule.applyToImageLabel(imageLabel, imageId, blockSize)
    local editableImage = PixelateModule.pixelate(imageId, blockSize)
    if editableImage then
        imageLabel.ImageContent = Content.fromObject(editableImage)
        return editableImage
    end
    return nil
end

function PixelateModule.clearCache()
    for k, v in pairs(cache) do
        v:Destroy()
    end
    cache = {}
end

return PixelateModule
