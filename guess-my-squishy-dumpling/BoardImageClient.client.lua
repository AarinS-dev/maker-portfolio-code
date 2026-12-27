--[[
    BoardImageClient - Builds each grid tile's hidden CharacterImage layer locally.

    The server used to create this ImageLabel (plus 5 attributes) on EVERY tile, which
    replicated a burst of instances/attributes to all clients whenever a board was set up
    (e.g. an Extreme grid = 400 ImageLabels + 2000 attribute writes in one go). Now the
    server only stamps a few attributes onto the grid model, and each client builds the
    layer itself from those attributes.

    This watcher rebuilds whenever a grid appears -- at match start, and again if the grid
    (or its whole table) streams back in -- so players who walk up mid-match still get the
    layer, exactly like the old server-replicated instances did.
]]
local RS = game:GetService("ReplicatedStorage")
local GridManager = require(RS:WaitForChild("GridManager"))
local DuelTables = workspace:WaitForChild("DuelTables")

-- Coalesce multiple ChildAdded/attribute events in the same frame into one rebuild,
-- so a grid streaming in tile-by-tile doesn't trigger O(n^2) work.
local pending = {}
local function scheduleBuild(grid)
    if pending[grid] then return end
    pending[grid] = true
    task.defer(function()
        pending[grid] = nil
        if grid.Parent then
            GridManager.buildClientImageLayer(grid)
        end
    end)
end

local function hookGrid(grid)
    if not grid:IsA("Model") then return end
    if not grid.Name:match("Grid$") then return end -- Board1Grid / Board2Grid only
    scheduleBuild(grid)
    -- Tiles may replicate / stream in after the grid model; rebuild as they arrive.
    grid.ChildAdded:Connect(function() scheduleBuild(grid) end)
    -- The grid's image attributes may replicate slightly after the model; rebuild when set.
    grid:GetAttributeChangedSignal("BoardImageId"):Connect(function() scheduleBuild(grid) end)
end

local function hookTable(tableModel)
    if not tableModel:IsA("Model") then return end
    for _, child in ipairs(tableModel:GetChildren()) do hookGrid(child) end
    tableModel.ChildAdded:Connect(hookGrid)
end

for _, child in ipairs(DuelTables:GetChildren()) do hookTable(child) end
DuelTables.ChildAdded:Connect(hookTable)