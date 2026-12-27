local PhysicsService = game:GetService("PhysicsService")
local Players = game:GetService("Players")

PhysicsService:RegisterCollisionGroup("PlayerCharacters")
PhysicsService:CollisionGroupSetCollidable("PlayerCharacters", "PlayerCharacters", false)

Players.PlayerAdded:Connect(function(player)
	player.CharacterAppearanceLoaded:Connect(function(char)
		for _, part in pairs(char:GetDescendants()) do
			if part:IsA("BasePart") then
				part.CollisionGroup = "PlayerCharacters"
			end
		end
	end)
end)