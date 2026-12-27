local ReplicatedStorage = game:GetService("ReplicatedStorage")

local RemoteEvents = ReplicatedStorage:WaitForChild("RemoteEvents")
local ManageCollisions = RemoteEvents:WaitForChild("ManageCollisions")

ManageCollisions.OnClientEvent:Connect(function(part, value)
	if not part then return end
	part.CanCollide = value
end)