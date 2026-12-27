local players = game:GetService("Players")
local DataStoreService = game:GetService("DataStoreService")
local ReplicatedStorage = game:GetService("ReplicatedStorage")

local DataBase = DataStoreService:GetDataStore("TutorialDataBaseMAIN2")

local RemoteEvents = ReplicatedStorage:WaitForChild("RemoteEvents")
local TutorialEvent = RemoteEvents:WaitForChild("TutorialEvent")
local TutorialPopUp = RemoteEvents:WaitForChild("TutorialPopUp")

local BindableEvents = ReplicatedStorage:WaitForChild("BindableEvents")
local TutorialEventB = BindableEvents:WaitForChild("TutorialEventB")

local PlayerTutorials = {}

local PlayerConnections = {}

players.PlayerAdded:Connect(function(player)
	PlayerConnections[player.UserId] = {}
	
	table.insert(PlayerConnections[player.UserId], player.CharacterAdded:Connect(function(character)
		local humanoid = character:WaitForChild("Humanoid")

		humanoid:GetPropertyChangedSignal("MoveDirection"):Connect(function()
			local tutorial = PlayerTutorials[player.UserId]
			if not tutorial then return end

			if tutorial["Step"] == 1 then
				tutorial["Completed"] = true
				TutorialEvent:FireClient(player, "UPDATE", tutorial)
			end
		end)
	end))
	
	local TutorialCompleted = Instance.new("BoolValue", player)
	TutorialCompleted.Name = "TutorialCompleted"
	
	local TutorialData
	DataBase:UpdateAsync("Tutorial_"..player.UserId, function(data)
		TutorialData = data
	end)

	if TutorialData then
		TutorialCompleted.Value = TutorialData
	end
	
	if not TutorialCompleted.Value then
		TutorialEvent:FireClient(player, "START")
		PlayerTutorials[player.UserId] = {["Step"] = 0; ["Completed"] = false;}
	end
end)

players.PlayerRemoving:Connect(function(player)
	local TutorialCompleted = player:WaitForChild("TutorialCompleted").Value
	
	DataBase:UpdateAsync("Tutorial_"..player.UserId, function(old)
		return TutorialCompleted
	end)
	
	PlayerTutorials[player.UserId] = nil
	
	if PlayerConnections[player.UserId] then
		for _, connection in PlayerConnections[player.UserId] do
			connection:Disconnect()
			connection = nil
		end
		PlayerConnections[player.UserId] = nil
	end
end)

TutorialEvent.OnServerEvent:Connect(function(player, request, exception)
	local tutorial = PlayerTutorials[player.UserId]
	if not tutorial then return end
	
	if request == "NEXT" then
		if not (tutorial["Completed"] or exception) then return end
		
		if tutorial["Step"] == 4 then
			player:WaitForChild("TutorialCompleted").Value = true
			PlayerTutorials[player.UserId] = nil
			TutorialEvent:FireClient(player, "END")
			task.wait(0.05)
			TutorialPopUp:FireClient(player, "Woo-hoo! Tutorial complete! Make sure to like and favorite the game! Have fun!")
		else
			tutorial["Step"] += 1	
			tutorial["Completed"] = false
			TutorialEvent:FireClient(player, "UPDATE", tutorial)
		end
	elseif request == "END" then
		player:WaitForChild("TutorialCompleted").Value = true
		PlayerTutorials[player.UserId] = nil
		TutorialEvent:FireClient(player, "END")
	end
end)

TutorialEventB.Event:Connect(function(player, step)	
	local tutorial = PlayerTutorials[player.UserId]
	if not tutorial then return end
			
	if tutorial["Step"] == step then
		tutorial["Completed"] = true
		TutorialEvent:FireClient(player, "UPDATE", tutorial)
	end
end)