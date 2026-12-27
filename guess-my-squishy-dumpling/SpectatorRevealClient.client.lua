local Players = game:GetService("Players")
local player = Players.LocalPlayer
local DuelTables = workspace:WaitForChild("DuelTables")

local function isSeatedAtTable(tableModel)
	local char = player.Character
	if not char then return false end
	local hum = char:FindFirstChildOfClass("Humanoid")
	if not hum or not hum.SeatPart then return false end
	return hum.SeatPart.Parent == tableModel
end

local function revealTile(tilePart)
	tilePart.Transparency = 1
	for _, d in ipairs(tilePart:GetChildren()) do
		if d:IsA("Decal") then d.Transparency = 1 end
	end
	local gui = tilePart:FindFirstChildWhichIsA("SurfaceGui")
	if not gui then return end
	for _, child in ipairs(gui:GetChildren()) do
		if child:IsA("ImageLabel") and child.Name ~= "CharacterImage" then
			child.Visible = false
		end
	end
	local charImg = gui:FindFirstChild("CharacterImage")
	if charImg then charImg.Visible = true end
end

local function watchTile(tilePart, tableModel)
	tilePart:GetAttributeChangedSignal("Revealed"):Connect(function()
		if tilePart:GetAttribute("Revealed") and not isSeatedAtTable(tableModel) then
			revealTile(tilePart)
		end
	end)
end

local function watchGrid(gridModel, tableModel)
	for _, part in ipairs(gridModel:GetChildren()) do
		if part:IsA("BasePart") then watchTile(part, tableModel) end
	end
	gridModel.ChildAdded:Connect(function(part)
		if part:IsA("BasePart") then watchTile(part, tableModel) end
	end)
end

local function watchTable(tableModel)
	for _, child in ipairs(tableModel:GetChildren()) do
		if child.Name:match("Grid$") then watchGrid(child, tableModel) end
	end
	tableModel.ChildAdded:Connect(function(child)
		if child.Name:match("Grid$") then watchGrid(child, tableModel) end
	end)
end

for _, t in ipairs(DuelTables:GetChildren()) do watchTable(t) end
DuelTables.ChildAdded:Connect(watchTable)
