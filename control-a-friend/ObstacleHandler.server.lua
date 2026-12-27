local TweenService = game:GetService("TweenService")
local players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local db = true

local BindableEvents = ReplicatedStorage:WaitForChild("BindableEvents")
local ResetPair = BindableEvents:WaitForChild("ResetPair")

local BindableFunctions = ReplicatedStorage:WaitForChild("BindableFunctions")
local GetPair = BindableFunctions:WaitForChild("GetPair")

local RemoteEvents = ReplicatedStorage:WaitForChild("RemoteEvents")
local ObstacleEvent = RemoteEvents:WaitForChild("ObstacleEvent")

local Maps = workspace:WaitForChild("Game"):GetChildren()

local baseplate = game.Workspace.Game.Grasslands.Map.Baseplate

--[[
baseplate.Touched:Connect(function(hit)
	local char = hit.Parent
	local hum = char:FindFirstChild("Humanoid")
	if hum and db then
		db = false
		hum.Health = 0 
		wait(1)
		db = true
	end
end)
-]]

local Damage = 15

local function DamagePartFunction(hit)
	local character = hit.Parent
	if not (character and players:GetPlayerFromCharacter(character)) then return end
	local humanoid = character:WaitForChild("Humanoid")
	if humanoid.Health - Damage <= 0 then
		ResetPair:Fire(players:GetPlayerFromCharacter(character).UserId)
	else
		humanoid.Health -= Damage
	end
end

local function GetTouchingParts(part)
	local connection = part.Touched:Connect(function() end)
	local results = part:GetTouchingParts()
	connection:Disconnect()
	return results
end

for _, map in Maps do
	local objects = map:FindFirstChild("Objects")
	if not objects then continue end
	
	local bridges = objects:WaitForChild("UpDown"):GetChildren()
	for i = 1, 3 do
		for _, bridge in bridges do
			if bridge.Name ~= "Bridge"..i then continue end
			coroutine.resume(coroutine.create(function()
				while true do
					TweenService:Create(bridge, TweenInfo.new(4), {Position = bridge.Position - Vector3.new(0, 30, 0)}):Play()
					task.wait(5)
					TweenService:Create(bridge, TweenInfo.new(4), {Position = bridge.Position + Vector3.new(0, 30, 0)}):Play()
					task.wait(10)
				end
			end))
		end
		task.wait(1)
	end
	
	local Spinners = objects:WaitForChild("Rotating"):GetChildren()
	for _, spinner in Spinners do
		local killPart = spinner:FindFirstChild("KillPart")
		if not killPart then continue end
		coroutine.resume(coroutine.create(function()
			while task.wait(0.005) do
				killPart.Orientation += Vector3.new(0, 1.5, 0)
			end
		end))
		killPart.Touched:Connect(DamagePartFunction)
	end	
	
	local DamageBricks = objects:WaitForChild("DamageBricks"):GetChildren()
	for _, brick in DamageBricks do
		brick.Touched:Connect(DamagePartFunction)
	end
	
	local Fades = objects:WaitForChild("Fades"):GetChildren()
	for _, fade in Fades do
		db = true
		fade.Touched:Connect(function(hit)
			if not (hit.Parent and players:GetPlayerFromCharacter(hit.Parent)) then return end
			ObstacleEvent:FireClient(players:GetPlayerFromCharacter(hit.Parent), "Fade", fade)
		end)
	end
	
	local function GetPeopleCount(SingleQuantity)
		local people = {}
		for _, part in SingleQuantity:GetTouchingParts() do
			local player = players:GetPlayerFromCharacter(part.Parent)
			if player and not table.find(people, player) then
				table.insert(people, player)
			end
		end
		return #people
	end
	
	local SingleQuantities = objects:WaitForChild("SingleQuantity"):GetChildren()
	for _, SingleQuantity in SingleQuantities do
		local people = 0
		
		SingleQuantity.Touched:Connect(function(hit)
			if not (hit.Parent and players:GetPlayerFromCharacter(hit.Parent)) then return end
			people = GetPeopleCount(SingleQuantity)
			if people >= 2 then
				SingleQuantity.Transparency = 1
				SingleQuantity.CanCollide = false
				task.wait(1)
				SingleQuantity.Transparency = 0
				SingleQuantity.CanCollide = true
			end
		end)
		
		SingleQuantity.TouchEnded:Connect(function(hit)
			if not (hit.Parent and players:GetPlayerFromCharacter(hit.Parent)) then return end
			people = GetPeopleCount(SingleQuantity)
		end)
	end
	
	local Bridges = objects:WaitForChild("Bridges")
	local Buttons = objects:WaitForChild("Buttons"):GetChildren()
	for _, button in Buttons do
		local data = {
			["Index"] = button:GetAttribute("Index");
			["Player"] = button:GetAttribute("Player");
			["Debounces"] = {};
		}
		data["Bridge"] = Bridges:WaitForChild("Bridge"..data["Index"])
		local trigger = button:WaitForChild("Trigger")
		local originalHeight = trigger.Position.Y
		local hitbox = button:WaitForChild("HitBox")
		hitbox.Touched:Connect(function(hit)
			local character = hit.Parent
			local player = players:GetPlayerFromCharacter(character)
			if not (character and player) then return end
			local pair = GetPair:Invoke(player)
			if not pair or pair["Player"..data["Player"]] ~= player then return end
			if table.find(data["Debounces"], player) then return end
			table.insert(data["Debounces"], player)
			for i = 1, 2 do
				local plr = pair["Player"..i]
				ObstacleEvent:FireClient(plr, "Button", trigger, {["Index"] = data["Index"]; ["Action"] = "Press"; ["Height"] = originalHeight; ["Bridge"] = data["Bridge"];})
			end

		end)
		hitbox.TouchEnded:Connect(function(hit)
			local character = hit.Parent
			local player = players:GetPlayerFromCharacter(character)
			if not (character and player) then return end
			local touchingParts = GetTouchingParts(hitbox)
			for _, part in character:GetChildren() do
				if table.find(touchingParts, part) then
					local flag = false
					task.delay(0.25, function()
						for _, part in character:GetChildren() do
							if table.find(touchingParts, part) then
								flag = true
								break
							end
						end
					end)
					if flag then
						return
					end
				end
			end
			local pair = GetPair:Invoke(player)
			if not pair or pair["Player"..data["Player"]] ~= player then return end
			for i = 1, 2 do
				ObstacleEvent:FireClient(pair["Player"..i], "Button", trigger, {["Index"] = data["Index"]; ["Action"] = "Unpress"; ["Height"] = originalHeight;})
			end
			task.wait(0.15)
			table.remove(data["Debounces"], table.find(data["Debounces"], player))
		end)
	end
end
