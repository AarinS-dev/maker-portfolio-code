local players = game:GetService("Players")
local BadgeService = game:GetService("BadgeService")
local MarketplaceService = game:GetService("MarketplaceService")
local AnalyticsService = game:GetService("AnalyticsService")
local HttpService = game:GetService("HttpService")
local Teams = game:GetService("Teams")
local DataStoreService = game:GetService("DataStoreService")
local ReplicatedStorage = game:GetService("ReplicatedStorage")

local DataBase = DataStoreService:GetDataStore("GameSaveData_2")
local LastWorldDB = DataStoreService:GetDataStore("LastWorldData_1")

local Templates = ReplicatedStorage:WaitForChild("Templates")
local CharacterOutlineTemplate = Templates:WaitForChild("CharacterOutline")
local NameHeader = Templates:WaitForChild("Header")
local VIPTrail = Templates:WaitForChild("VIPTrail")
local TagLabel = Templates:WaitForChild("TagLabel")
local PushPrompt = Templates:WaitForChild("PushPrompt")

local BindableEvents = ReplicatedStorage:WaitForChild("BindableEvents")
local ResetPairE = BindableEvents:WaitForChild("ResetPair")
local SkipStage = BindableEvents:WaitForChild("SkipStage")
local RevivePairE = BindableEvents:WaitForChild("RevivePair")
local TutorialEventB = BindableEvents:WaitForChild("TutorialEventB")
local UnlockWorld = BindableEvents:WaitForChild("UnlockWorld")

local BindableFunctions = ReplicatedStorage:WaitForChild("BindableFunctions")
local GetPairBF = BindableFunctions:WaitForChild("GetPair")

local RemoteEvents = ReplicatedStorage:WaitForChild("RemoteEvents")
local PairEvent = RemoteEvents:WaitForChild("PairEvent")
local CameraEvent = RemoteEvents:WaitForChild("CameraEvent")
local OutlineEvent = RemoteEvents:WaitForChild("OutlineEvent")
local LeavePairEvent = RemoteEvents:WaitForChild("LeavePairEvent")
local NotifyEvent = RemoteEvents:WaitForChild("NotifyEvent")
local DeathEvent = RemoteEvents:WaitForChild("DeathEvent")
local ClaimCheckpoint = RemoteEvents:WaitForChild("ClaimCheckpoint")
local CheckpointEvent = RemoteEvents:WaitForChild("CheckpointEvent")
local ChangeWorld = RemoteEvents:WaitForChild("ChangeWorld")
local ManageCollisions = RemoteEvents:WaitForChild("ManageCollisions")
local Controllers = ReplicatedStorage:WaitForChild("ControllerSkins")
local SwitchContr = BindableEvents:WaitForChild("SwitchController")
local WaitingEvent = RemoteEvents:WaitForChild("WaitingEvent")
local UpdatePercentage = RemoteEvents:WaitForChild("UpdatePercentage")
local ReviveEvent = RemoteEvents:WaitForChild("ReviveEvent")
local SkipEvent = RemoteEvents:WaitForChild("SkipEvent")
local AddYouLabel = RemoteEvents:WaitForChild("AddYouLabel")
local TutorialPopUp = RemoteEvents:WaitForChild("TutorialPopUp")
local UpdateWorldList = RemoteEvents:WaitForChild("UpdateWorldList")

local RemoteFunctions = ReplicatedStorage:WaitForChild("RemoteFunctions")
local GetPair = RemoteFunctions:WaitForChild("GetPair")
local GetAllPairs = RemoteFunctions:WaitForChild("GetAllPairs")
local GetWorlds = RemoteFunctions:WaitForChild("GetWorlds")

local Ragdoll = require(ReplicatedStorage:WaitForChild("Ragdoll"))

local funnelSessionId = HttpService:GenerateGUID()

local GroupID = 34835668
local GroupTags = {
	["👑・Owner"] = {
		["Tag"] = "[⭐ OWNER]";
		["Colour"] = Color3.fromRGB(255, 128, 0);
	};
	["👷‍♂️・Developer"] = {
		["Tag"] = "[🛠️ DEV]";
		["Colour"] = Color3.fromRGB(60, 255, 0);
	};
	["🛡️・Moderator"] = {
		["Tag"] = "[🛡️ MOD]";
		["Colour"] = Color3.fromRGB(255, 0, 0);
	};
	["❄️ Pagoooo"] = {
		["Tag"] = "[❄️ PAGO]";
		["Colour"] = Color3.fromRGB(150, 250, 255);
	};
}

local WorldOrder = {"Grasslands", "Snow", "Forest"}

local Maps = {
	["Grasslands"] = workspace:WaitForChild("Game"):WaitForChild("Grasslands");
	["Snow"] = workspace:WaitForChild("Game"):WaitForChild("Snow");
	["Forest"] = workspace:WaitForChild("Game"):WaitForChild("Forest");
}

local MapBadges = {
	["Grasslands"] = 2953650278530885;
	["Snow"] = 84667794829962;
	["Forest"] = 1430593605658071;
}

local PairCount = workspace:WaitForChild("PairCount")
local Chambers = workspace:WaitForChild("Chambers")
local TutorialAreas = workspace:WaitForChild("TutorialAreas")
local LobbyHitboxes = workspace:WaitForChild("LobbyHitboxes")

local StartTP = Maps["Grasslands"]:WaitForChild("Map"):WaitForChild("StartTp")

local Beam = script:WaitForChild("Beam")
	
local Pairs = {}

local WorldPositions = {}

local CurrentWorld = {}

local GroupRoles = {}

local PlayerWorlds = {}

for World,Map in pairs(Maps) do
	WorldPositions[World] = Map.SpawnLocation.Position
end

local PlayerConnections = {}

local function ApplyDescription(character, playerId)	
	local success, err = pcall(function()
		character:WaitForChild("Humanoid"):ApplyDescription(players:GetHumanoidDescriptionFromUserId(playerId))
	end)
	if err then
		warn(err)
	end
end

local function SetPositionAtWorld(player, world)
	local Teleported = false
	local Attempts = 0

	repeat
		local s,e = pcall(function()
			player.Character.HumanoidRootPart.CFrame = CFrame.new(WorldPositions[world])
		end) 
		if s then Teleported = true end 
		Attempts+=1
		task.wait(0.25)
	until Teleported or Attempts >= 25
end

local function LoadGameSave(player)
	local data
	local success, err = pcall(function()
		data = HttpService:JSONDecode(DataBase:GetAsync("GameSave_"..player.UserId))
	end)
	PlayerWorlds[player.UserId] = {"Grasslands"}
	if data then
		for name, value in pairs(data) do
			local object = player:FindFirstChild(name)
			if object then
				object.Value = value
			end
		end
		if data["Worlds"] then
			PlayerWorlds[player.UserId] = data["Worlds"]
		elseif data["World"] then
			for _, world in WorldOrder do
				if not table.find(PlayerWorlds[player.UserId], world) then
					table.insert(PlayerWorlds[player.UserId], world)
				end
				if world == data["World"] then
					break
				end
			end
		end
	end

	local data1
	local success1, err1 = pcall(function()
		data1 = LastWorldDB:GetAsync(tostring(player.UserId))
	end)
	if data1 then
		CurrentWorld[player.UserId] = data1
		player.Team = Teams[data1]
		SetPositionAtWorld(player, data1)
		ChangeWorld:FireClient(player, data1)
	else
		CurrentWorld[player.UserId] = "Grasslands"
		player.Team = Teams["Grasslands"]
		SetPositionAtWorld(player, "Grasslands")
	end
end

local function SaveGameSave(player)
	local success, err = pcall(function()
		DataBase:SetAsync("GameSave_"..player.UserId, HttpService:JSONEncode({["Worlds"] = PlayerWorlds[player.UserId]; ["Checkpoint"] = player:WaitForChild("Checkpoint").Value}))
	end)
	if err then
		warn("Couldn't save "..player.."'s game save: "..err)
	end

	local success1, err1 = pcall(function()
		LastWorldDB:SetAsync(tostring(player.UserId), CurrentWorld[player.UserId] or player.Team.Name or "Grasslands")
	end)
	if err1 then
		warn("Error while saving "..player.UserId.."'s last world: "..err1)
	end

	CurrentWorld[player.UserId] = nil
end

local function FindPairByUserId(UserId)
	for i, pair in Pairs do
		if pair["Player1"].UserId == UserId or pair["Player2"].UserId == UserId then
			return i, pair
		end
	end
end

local function ResetPair(pair)
	pair["Resetting"] = true
	pair["LastDeathEpoch"] = os.time()
	if pair["StarterReset"] then
		pair["DeathsUntilSkipPopUp"] -= 1
		pair["DeathsUntilRevivePopUp"] -= 1
		local SkipPopUp = (pair["DeathsUntilSkipPopUp"] <= 0)
		local RevivePopUp = (pair["DeathsUntilRevivePopUp"] <= 0)
		for i = 1, 2 do
			DeathEvent:FireClient(pair["Player"..i])
			if SkipPopUp then
				SkipEvent:FireClient(pair["Player"..i], "DEATH")
			elseif RevivePopUp then
				ReviveEvent:FireClient(pair["Player"..i], "DEATH")
			end
		end
		if SkipPopUp then
			pair["DeathsUntilSkipPopUp"] = 7
		end
		if RevivePopUp then
			pair["DeathsUntilRevivePopUp"] = 3
		end
	end
	task.wait(0.25)

	local map = Maps[pair["World"]]

	local SpawnPart = map:WaitForChild("Checkpoints"):FindFirstChild(tostring(pair["Checkpoint"]))

	if not SpawnPart then
		SpawnPart = map:WaitForChild("Map"):WaitForChild("StartTp")
	else
		SpawnPart = SpawnPart:FindFirstChild("Tp")
	end

	for i = 1, 2 do
		local character = pair["Player"..i].Character
		if not character then
			pair["Player"..i].CharacterAppearanceLoaded:Wait()
			character = pair["Player"..i].Character
			task.wait(0.25)
		end
		character:WaitForChild("HumanoidRootPart", 60).CFrame = SpawnPart.CFrame
		task.delay(0.5, function()
			local Humanoid = character:WaitForChild("Humanoid")
			Humanoid.Health = Humanoid.MaxHealth
		end)
	end	
	
	task.wait(0.1)
	
	pair["Resetting"] = false
end

local function RevivePair(playerId)
	local index, pair = FindPairByUserId(playerId)
	if not pair then return end

	local LastDeatEpoch = pair["LastDeathEpoch"]

	for i = 1, 2 do
		local plr = pair["Player"..i]

		ReviveEvent:FireClient(plr, "REVIVE")

		local character = plr.Character
		if not character then
			plr.CharacterAdded:Wait()
			character = plr.Character
		end

		local ReviveCFrame = nil

		for ms = ((os.time()-LastDeatEpoch)*10)+10, 5, -1 do
			local distance = #pair["ReviveCFrames"..i]-ms
			if distance >= 0 then
				ReviveCFrame = pair["ReviveCFrames"..i][distance]
				break
			end
		end

		if not ReviveCFrame then continue end

		character:WaitForChild("HumanoidRootPart").CFrame = ReviveCFrame
	end
end


local function SkipPair(playerId)
	local index, pair = FindPairByUserId(playerId)
	if not pair then return end
	local Checkpoints = Maps[pair["World"]]:WaitForChild("Checkpoints")
	local NewCheckpoint = pair["Checkpoint"]+1
	if NewCheckpoint > #Checkpoints:GetChildren() then
		local WinPart = Maps[pair["World"]]:WaitForChild("Map"):WaitForChild("WinPart")
		local character = pair["Player1"].Character
		while not character do
			character = pair["Player1"].Character
			task.wait()
		end
		local HumanoidRootPart = character:WaitForChild("HumanoidRootPart")	
		HumanoidRootPart.CFrame = WinPart.CFrame
	else
		local teleportPart = Checkpoints:WaitForChild(tostring(NewCheckpoint), 10):WaitForChild("Tp", 10)
		for i = 1, 2 do
			local character = pair["Player"..i].Character
			while not character do
				character = pair["Player"..i].Character
				task.wait()
			end
			local HumanoidRootPart = character:WaitForChild("HumanoidRootPart")	
			HumanoidRootPart.CFrame = teleportPart.CFrame
		end	
	end
	for i = 1, 2 do
		SkipEvent:FireClient(pair["Player"..i], "SKIP")
	end
end

local function GetTouchingParts(part)
	local connection = part.Touched:Connect(function() end)
	local results = part:GetTouchingParts()
	connection:Disconnect()
	return results
end

local function FormMessage(data)
	return '<font color="#'..data["Colour"]..'">'..data["Text"]..'</font>'
end

local function SwitchController(plr, name)
	local index, pair = FindPairByUserId(plr.UserId)
	if not pair then return end

	for i = 1, 2 do
		if pair["Player"..i].UserId ~= plr.UserId then
			index = i
		end
	end

	local controller = Controllers:FindFirstChild(name)
	if not controller then controller = Controllers:FindFirstChild("Basic Controller") end
	local has, _ = BindableFunctions:WaitForChild("GetSkinServer"):Invoke(plr, name)
	if has then
		local chr = nil
		repeat
			chr = pair["Char"..index]
		until chr ~= nil
		local RLA = chr:WaitForChild("Right Arm")

		local ControllerCFrame = nil

		for _, old in chr:GetChildren() do
			if old.Name == "Controller" then
				ControllerCFrame = old.CFrame
				old:Destroy()
				break
			end
		end

		task.wait()

		local NewController = controller:WaitForChild("Controller"):Clone()
		if ControllerCFrame then
			NewController.CFrame = ControllerCFrame
		else
			NewController.CFrame = RLA.CFrame
			NewController.Position -= Vector3.new(0, 0.85, 1.176)
		end
		NewController.Parent = chr

		local Weld = Instance.new("WeldConstraint", NewController)
		Weld.Part0 = RLA
		Weld.Part1 = NewController
	end
end

local function GetMap(player, requester)
	local PlayerWorld = player:WaitForChild("World", 60)
	if PlayerWorld == requester:WaitForChild("World", 60) then
		return PlayerWorld
	end

	return "Grasslands"
end

ResetPairE.Event:Connect(function(userId)
	local index, pair = FindPairByUserId(userId)
	if not pair then return end
	ResetPair(pair)
end)

SkipStage.Event:Connect(SkipPair)

GetPair.OnServerInvoke = function(player)
	local index, pair = FindPairByUserId(player.UserId)
	return pair
end

GetPairBF.OnInvoke = function(player)
	local index, pair = FindPairByUserId(player.UserId)
	return pair
end

GetAllPairs.OnServerInvoke = function()
	return Pairs
end

RevivePairE.Event:Connect(RevivePair)

ReviveEvent.OnServerEvent:Connect(function(player, request)
	if request == "gamepass" then
		if MarketplaceService:UserOwnsGamePassAsync(player.UserId, 945403608) then
			RevivePair(player.UserId)
		end
	end
end)

SkipEvent.OnServerEvent:Connect(function(player, request)
	if request == "value" then
		local Skips = player:WaitForChild("Skips")
		if Skips.Value > 0 then
			Skips.Value -= 1
			SkipPair(player.UserId)
		end
	end
end)

UnlockWorld.Event:Connect(function(player, world)
	local playerWorldArray = PlayerWorlds[player.UserId]
	if not table.find(playerWorldArray, world) then
		table.insert(playerWorldArray, world)
		UpdateWorldList:FireClient(player)
	end
end)

CheckpointEvent.OnServerEvent:Connect(function(player, selections)
	local index, pair = FindPairByUserId(player.UserId)

	local map = Maps[selections["World"]]
	if pair then
		local SpawnPart = map:WaitForChild("Checkpoints"):FindFirstChild(tostring(selections["Checkpoint"]))

		if not SpawnPart then
			SpawnPart = map:WaitForChild("Map"):WaitForChild("StartTp")
		else
			SpawnPart = SpawnPart:FindFirstChild("Tp")
		end

		pair["WorldStart"] = os.clock()

		for i = 1, 2 do
			if not table.find(PlayerWorlds[player.UserId], selections["World"]) then return end
			--if pair["Player"..i]:WaitForChild("Checkpoint").Value < selections["Checkpoint"] and table.find(WorldOrder, pair["Player"..i]:WaitForChild("World").Value) == table.find(WorldOrder, selections["World"]) then return end

			Pairs[index]["World"] = selections["World"]
			pair["Player"..i].Team = Teams:FindFirstChild(selections["World"])
			Pairs[index]["Checkpoint"] = 0

			UpdatePercentage:FireClient(pair["Player"..i], pair)
			ChangeWorld:FireClient(pair["Player"..i], selections["World"])

			pair["Player"..i].Character:WaitForChild("HumanoidRootPart").CFrame = SpawnPart.CFrame
		end
	else
		ChangeWorld:FireClient(player, selections["World"])
		player.Team = Teams:FindFirstChild(selections["World"])
		local SpawnPart = map:WaitForChild("SpawnLocation")
		player.Character:WaitForChild("HumanoidRootPart").CFrame = SpawnPart.CFrame
	end
end)

local function PairTogether(player, requester)
	if player == nil and requester then
		requester:LoadCharacter()
		return
	elseif requester == nil and player then
		player:LoadCharacter()
		return
	end
	local targetmap = GetMap(player, requester)
	table.insert(Pairs, {["Player1"] = requester; ["Player2"] = player; ["World"] = targetmap; ["Checkpoint"] = 0; ["WorldStart"] = os.clock(); ["Char1"] = requester.Character; ["Char2"] = player.Character; ["Player1CheckpointObject"] = nil; ["Player2CheckpointObject"] = nil; ["ReviveCFrames1"] = {}; ["ReviveCFrames2"] = {}; ["DeathsUntilSkipPopUp"] = 7; ["DeathsUntilRevivePopUp"] = 3; ["Resetting"] = false; ["LastDeathEpoch"] = os.time(); ["StarterReset"] = false; ["LastDistanceReminderEpoch"] = 0;})
	local PlayerPairValue = player:WaitForChild("Pair", 60)
	if PlayerPairValue then
		PlayerPairValue.Value = requester
	end
	local RequesterPairValue = requester:WaitForChild("Pair", 60)
	if RequesterPairValue then
		RequesterPairValue.Value = player
	end
	for index, pair in Pairs do
		for i = 1, 2 do
			if pair["Player"..i] == nil then
				table.remove(Pairs, index)
				break
			end
		end
	end
	PairCount.Value = #Pairs
	task.spawn(function()
		task.wait(3)
		if player == nil and requester then
			table.remove(Pairs, FindPairByUserId(requester.UserId))
			RequesterPairValue.Value = nil
			requester:LoadCharacter()
		elseif requester == nil and player then
			table.remove(Pairs, FindPairByUserId(player.UserId))
			PlayerPairValue.Value = nil
			player:LoadCharacter()
		end
	end)
end


GetWorlds.OnServerInvoke = function(_, userId)
	return PlayerWorlds[userId]
end

LeavePairEvent.OnServerEvent:Connect(function(player)		
	local pair = player:WaitForChild("Pair")

	if not pair.Value then
		for _, Chamber in pairs(Chambers:GetChildren()) do
			local Player1Value = Chamber:FindFirstChild("Player1") :: ObjectValue
			local Player2Value = Chamber:FindFirstChild("Player2") :: ObjectValue
			if Player1Value and Player2Value then
				if Player1Value.Value == player then
					if player.Character then
						player.Character:PivotTo(player.Character:GetPivot() * CFrame.new(0, 0, -10))
						local HumanoidRootPart = player.Character:FindFirstChild("HumanoidRootPart") :: BasePart
						if HumanoidRootPart and HumanoidRootPart:IsA("BasePart") then
							HumanoidRootPart.Anchored = false
						end
						local characterOutline = player.Character:FindFirstChild("CharacterOutline")
						if characterOutline then
							characterOutline:Destroy()
						end
					end
					Player1Value.Value = nil
					if Player2Value.Value then
						NotifyEvent:FireClient(Player2Value.Value, "Pair abandoned!", false)
					end
				elseif Player2Value.Value == player then
					if player.Character then
						player.Character:PivotTo(player.Character:GetPivot() * CFrame.new(0, 0, -10))
						local HumanoidRootPart = player.Character:FindFirstChild("HumanoidRootPart") :: BasePart
						if HumanoidRootPart and HumanoidRootPart:IsA("BasePart") then
							HumanoidRootPart.Anchored = false
						end
						local characterOutline = player.Character:FindFirstChild("CharacterOutline")
						if characterOutline then
							characterOutline:Destroy()
						end
					end
					Player2Value.Value = nil
					if Player1Value.Value then
						NotifyEvent:FireClient(Player1Value.Value, "Pair abandoned!", false)
					end
				end
			end
		end
		return
	end
	
	NotifyEvent:FireClient(pair.Value, "Pair abandoned!", false)
	pair.Value:WaitForChild("Pair").Value = nil
	pair.Value = nil
	PairCount.Value -= 1
	task.spawn(function()
		task.wait(1)
		PairCount.Value = #Pairs
	end)
end)

SwitchContr.Event:Connect(SwitchController)

local function GetMatchingWorld(Player1,Player2)
	if Player1.Team == Player2.Team then
		return Player1.Team.Name
	else
		return "Grasslands"
	end
end

players.PlayerAdded:Connect(function(player)	
	PlayerConnections[player.UserId] = {}
	
	if not BadgeService:UserHasBadgeAsync(player.UserId, 1421253031087893) then
		BadgeService:AwardBadge(player.UserId, 1421253031087893)
	end
	
	pcall(function()
		GroupRoles[player.UserId] = player:GetRoleInGroup(GroupID)	
	end)
		
	pcall(function()
		AnalyticsService:LogOnboardingFunnelStepEvent(
			player,
			1,
			"Lobby"
		)
	end)
	
	table.insert(PlayerConnections[player.UserId], player:GetPropertyChangedSignal("Team"):Connect(function()
		CurrentWorld[player.UserId] = player.Team.Name
	end))

	local Pair = Instance.new("ObjectValue", player)
	Pair.Name = "Pair"

	table.insert(PlayerConnections[player.UserId], Pair:GetPropertyChangedSignal("Value"):Connect(function()		
		local pairPlayer  = Pair.Value
		local character = player.Character
		if not character then
			player.CharacterAppearanceLoaded:Wait()
		end
		local Humanoid = character:WaitForChild("Humanoid")
		local HumanoidRootPart = character:WaitForChild("HumanoidRootPart")

		local name = player.Name

		local pairIndex, pair = FindPairByUserId(player.UserId)

		local NewController = character:FindFirstChild("Controller")

		if NewController then
			NewController:Destroy()
		end

		UpdatePercentage:FireClient(player)

		if pairPlayer then
			if not BadgeService:UserHasBadgeAsync(player.UserId, 3199817013797580) then
				BadgeService:AwardBadge(player.UserId, 3199817013797580)
			end
			PairEvent:FireClient(player, pairPlayer)
			pair["World"] = GetMatchingWorld(pair["Player1"], pair["Player2"])
			SetPositionAtWorld(pair["Player1"], pair["World"])
			SetPositionAtWorld(pair["Player2"], pair["World"])

			local StartTP_Pair = game.Workspace.Game[pair["World"]].Map.StartTp

			NotifyEvent:FireClient(player, "The pair has been created!", true)
			name = pairPlayer.Name
			if pairPlayer.UserId >= 0 then ApplyDescription(Humanoid.Parent, pairPlayer.UserId) end
			HumanoidRootPart.CFrame = StartTP_Pair.CFrame
			local PairCharacter = pairPlayer.Character
			while not PairCharacter do
				PairCharacter = pairPlayer.Character
				task.wait()
			end
			CameraEvent:FireClient(player, PairCharacter)
			local CharacterOutline = character:FindFirstChild("CharacterOutline")
			if not CharacterOutline then
				CharacterOutline = CharacterOutlineTemplate:Clone()
				CharacterOutline.Parent = character
			end
			
			local playerPartName = ""

			local playerIndex = nil

			if pair["Player1"].UserId == player.UserId then
				AddYouLabel:FireClient(player, character, Color3.fromRGB(0, 0, 255))
				CharacterOutline.OutlineColor = Color3.fromRGB(0, 0, 255)
				playerPartName = "BluePart"
				playerIndex = 1
			elseif pair["Player2"].UserId == player.UserId then
				AddYouLabel:FireClient(player, character, Color3.fromRGB(255, 0, 0))
				CharacterOutline.OutlineColor = Color3.fromRGB(255, 0, 0)		
				playerPartName = "RedPart"
				playerIndex = 2
			end
			
			OutlineEvent:FireAllClients(CharacterOutline, false)
			for i = 1, 2 do
				OutlineEvent:FireClient(pair["Player"..i], CharacterOutline, true)
			end

			for _, map in pairs(Maps) do
				local playerParts = map:WaitForChild("Objects"):WaitForChild("PlayerParts"):GetChildren()
				for _, part in playerParts do
					ManageCollisions:FireClient(player, part, (part.Name == playerPartName))
				end
			end

			local character = player.Character
			if not character then
				player.CharacterAppearanceLoaded:Wait()
				character = player.Character
			end

			HumanoidRootPart = character:WaitForChild("HumanoidRootPart")

			TutorialEventB:Fire(player, 0)

			task.spawn(function()
				while HumanoidRootPart and Pair.Value and task.wait(0.1) do
					task.spawn(function()
						local HRPCFrame = HumanoidRootPart.CFrame
						table.insert(pair["ReviveCFrames"..playerIndex], HRPCFrame)
						task.wait(30)
						if pair then
							table.remove(pair["ReviveCFrames"..playerIndex], table.find(pair["ReviveCFrames"..playerIndex], HRPCFrame))
						end
					end)
				end
			end)

			task.spawn(function()				
				task.spawn(function()
					local pairCharacter = pairPlayer.Character
					local pairHumanoid = pairCharacter:WaitForChild("Humanoid", 60)
					local hrp1, hrp2 = HumanoidRootPart, pairCharacter:WaitForChild("HumanoidRootPart", 60)
					if hrp1:FindFirstChildOfClass("Beam") or hrp2:FindFirstChildOfClass("Beam") then return end
					local a1, a2 = Instance.new("Attachment"), Instance.new("Attachment")
					a1.Parent = hrp1
					a2.Parent = hrp2

					local beam = Beam:Clone()
					beam.Attachment0 = a1
					beam.Attachment1 = a2

					beam.Parent = hrp1

					local beamConnection = nil
					beamConnection = Humanoid:GetPropertyChangedSignal("MoveDirection"):Connect(function()
						while Humanoid.MoveDirection.Magnitude > 0 do
							if not (hrp1 and hrp2) then beamConnection:Disconnect() end
							local percentage = math.clamp((hrp1.Position - hrp2.Position).Magnitude/75, 0, 1)
							beam.Color = ColorSequence.new(Color3.fromRGB(255, 255, 255):Lerp(Color3.fromRGB(255, 0, 0), percentage))
							if percentage >= 0.85 and pair["LastDistanceReminderEpoch"] + 120 <= os.time() then
								pair["LastDistanceReminderEpoch"] = os.time()
								for i = 1, 2 do
									TutorialPopUp:FireClient(pair["Player"..i], "Stay close to your buddy so you can keep playing together, if you go too far, you’ll lose control!")
								end
							end
							task.wait(0.05)
						end
					end)
					
					local beamConnection2 = nil
					beamConnection2 = pairHumanoid:GetPropertyChangedSignal("MoveDirection"):Connect(function()
						while pairHumanoid.MoveDirection.Magnitude > 0 do
							if not (hrp1 and hrp2) then beamConnection2:Disconnect() end
							local percentage = math.clamp((hrp1.Position - hrp2.Position).Magnitude/75, 0, 1)
							beam.Color = ColorSequence.new(Color3.fromRGB(255, 255, 255):Lerp(Color3.fromRGB(255, 0, 0), percentage))
							if percentage >= 0.85 and pair["LastDistanceReminderEpoch"] + 120 <= os.time() then
								pair["LastDistanceReminderEpoch"] = os.time()
								for i = 1, 2 do
									TutorialPopUp:FireClient(pair["Player"..i], "Stay close to your buddy so you can keep playing together, if you go too far, you’ll lose control!")
								end
							end
							task.wait(0.05)
						end
					end)
				end)

				--[[
				NewController = Controller:Clone()
				NewController.CFrame = RightLowerArm.CFrame
				NewController.Position -= Vector3.new(0.375, 0.576, 1.254)
				NewController.Parent = character
				local Weld = Instance.new("WeldConstraint", NewController)
				Weld.Part0 = RightLowerArm
				Weld.Part1 = NewController]]

				SwitchController(player, player:WaitForChild("EquippedSkin").Value or "Basic Controller")
			end)

			task.spawn(function()
				task.wait(2)
				--player:LoadCharacter()
				task.wait(5)
				pair["StarterReset"] = true
			end)
		else			
			if pairIndex then
				table.remove(Pairs, pairIndex)
			end
			if player.UserId >= 0 then
				ApplyDescription(Humanoid.Parent, player.UserId)
			end
			local beam = HumanoidRootPart:FindFirstChild(Beam.Name)
			if beam then
				beam:Destroy()
			end

			local SpawnPart = Maps[CurrentWorld[player.UserId] or player.Team.Name or "Grasslands"]:WaitForChild("SpawnLocation")

			HumanoidRootPart.CFrame = SpawnPart.CFrame
			HumanoidRootPart.CFrame = SpawnPart.CFrame

			local characterOutline = character:FindFirstChild("CharacterOutline")
			if not characterOutline then
				characterOutline = CharacterOutlineTemplate:Clone()
				characterOutline.Parent = character
			end

			CameraEvent:FireClient(player, character)
			OutlineEvent:FireAllClients(characterOutline, false)
			AddYouLabel:FireClient(player, character, nil, true)
		end

		for _, part in pairs(character:GetDescendants()) do
			if part:IsA("BasePart") then
				part.CollisionGroup = "PlayerCharacters"
			end
		end

		task.wait(0.5)

		task.spawn(function()
			local Head = character:WaitForChild("Head")

			local header = character:FindFirstChild("Header")

			if header then 
				header:Destroy()
			end

			header = NameHeader:Clone()
			header.CFrame = Head.CFrame 
			header.Position += Vector3.new(0, 2.75, 0)
			header.Parent = character
			local Weld = Instance.new("WeldConstraint", header)
			Weld.Part0 = Head
			Weld.Part1 = header
			local HeaderGui = header:WaitForChild("HeaderGui")
			local NameLabel = HeaderGui:WaitForChild("NameLabel")
			NameLabel.Text = '<stroke color="#000000" joins="miter" thickness="2" transparency="0">'..name.."</stroke>"

			local trail = character:FindFirstChild(VIPTrail.Name)

			if trail then 
				trail:Destroy()
			end

			trail = VIPTrail:Clone()
			trail.CFrame = HumanoidRootPart.CFrame
			trail.Parent = character
			local Weld = Instance.new("WeldConstraint")
			Weld.Parent = trail
			Weld.Part0 = HumanoidRootPart
			Weld.Part1 = trail

			local GroupTag
			local VIP
			if pairPlayer then
				VIP = pairPlayer:WaitForChild("Gamepasses"):WaitForChild("VIP")
				GroupTag = GroupTags[GroupRoles[pairPlayer.UserId]]
				local NewPushPrompt = PushPrompt:Clone()
				NewPushPrompt.Parent = character
			else
				VIP = player:WaitForChild("Gamepasses"):WaitForChild("VIP")
				if GroupRoles[player.UserId] == nil then
					local s, e = pcall(function()
						GroupRoles[player.UserId] = player:GetRoleInGroup(GroupID)	
					end)
					if e then
						warn(e)
					end
				end
				GroupTag = GroupTags[GroupRoles[player.UserId]]
				local OldPushPrompt = character:FindFirstChild("PushPrompt")
				if OldPushPrompt then
					OldPushPrompt:Destroy()
				end
			end
			task.wait(0.25)
			local trailEffect = trail:FindFirstChild("Trail")
			if trailEffect then
				trailEffect.Enabled = VIP.Value
			end
			if GroupTag and VIP.Value then
				local VIPLabel = TagLabel:Clone()
				VIPLabel.Parent = HeaderGui
				VIPLabel.Position = UDim2.new(0.5, 0, 0.65, 0)
				VIPLabel.Text = '<stroke color="#000000" joins="miter" thickness="2" transparency="0">'..FormMessage({["Colour"] = Color3.fromRGB(255, 179, 0):ToHex(); ["Text"] = " [👑 VIP]"})..'</stroke>'
				local GroupLabel = TagLabel:Clone()
				GroupLabel.Parent = HeaderGui
				GroupLabel.Position = UDim2.new(0.5, 0, 0.75, 0)
				GroupLabel.Text = '<stroke color="#000000" joins="miter" thickness="2" transparency="0">'..FormMessage({["Colour"] = GroupTag["Colour"]:ToHex(); ["Text"] = GroupTag["Tag"]})..'</stroke>'
			elseif VIP.Value then
				local VIPLabel = TagLabel:Clone()
				VIPLabel.Parent = HeaderGui
				VIPLabel.Position = UDim2.new(0.5, 0, 0.75, 0)
				VIPLabel.Text = '<stroke color="#000000" joins="miter" thickness="2" transparency="0">'..FormMessage({["Colour"] = Color3.fromRGB(255, 179, 0):ToHex(); ["Text"] = " [👑 VIP]"})..'</stroke>'
			elseif GroupTag then
				local GroupLabel = TagLabel:Clone()
				GroupLabel.Parent = HeaderGui
				GroupLabel.Position = UDim2.new(0.5, 0, 0.75, 0)
				GroupLabel.Text = '<stroke color="#000000" joins="miter" thickness="2" transparency="0">'..FormMessage({["Colour"] = GroupTag["Colour"]:ToHex(); ["Text"] = GroupTag["Tag"]})..'</stroke>'
			end
		end)
	end))

	local World = Instance.new("StringValue", player)
	World.Name = "World"
	World.Value = "Grasslands"

	local Checkpoint = Instance.new("NumberValue", player)
	Checkpoint.Name = "Checkpoint"
	Checkpoint.Value = 0

	LoadGameSave(player)

	--[[
	for _, pair in Pairs do
		for i = 1, 2 do
			local pairCharacter = pair["Player"..i].Character
			while not pairCharacter do
				pairCharacter = pair["Player"..i].Character
				task.wait()
			end
		end
	end
	--]]

	local Coins = player:WaitForChild("Coins", 60)

	local Gamepasses = player:WaitForChild("Gamepasses", 60)
	local VIP = Gamepasses:WaitForChild("VIP", 60)

	if PlayerConnections[player.UserId] == nil then
		PlayerConnections[player.UserId] = {}
	end

	table.insert(PlayerConnections[player.UserId], World:GetPropertyChangedSignal("Value"):Connect(function()
		Checkpoint.Value = 0
		player.Team = Teams:FindFirstChild(World.Value)

		local map = Maps[World.Value]

		if Pair.Value then
			local start = map:FindFirstChild("Map"):FindFirstChild("StartTp")
			player.Character:PivotTo(start.CFrame)
		else
			local spawns = {}
			for _, v in pairs(map:GetChildren()) do
				if v:IsA("SpawnLocation") then
					table.insert(spawns, v)
				end
			end

			local randomSpawn = spawns[math.random(1, #spawns)]
			player.Character:PivotTo(randomSpawn.CFrame)
		end
	end))

	local char = player.Character
	
	if not char then
		player.CharacterAppearanceLoaded:Wait()
	end

	char = player.Character

	local CharacterOutline = CharacterOutlineTemplate:Clone()
	CharacterOutline.Parent = char

	local function AddTemplates(character)
		local Humanoid = character:WaitForChild("Humanoid", 60)
		local HumanoidRootPart = character:WaitForChild("HumanoidRootPart", 60)
		local Head = character:WaitForChild("Head", 60)

		local PlayerPair = Pair.Value

		if not CharacterOutline then
			CharacterOutline = CharacterOutlineTemplate:Clone()
			CharacterOutline.Parent = character
		end

		local NewPushPrompt = PushPrompt:Clone()
		NewPushPrompt.Parent = character
		
		if PlayerPair then
			
			local index, pair = FindPairByUserId(player.UserId)

			if not pair then return end
			if pair["Player1"] == nil or pair["Player2"] == nil then
				table.remove(Pairs, index)
				Pair.Value = nil
			end

			local plrIndex = 1
			if pair["Player2"].UserId == player.UserId then
				plrIndex = 2
			end

			pair["Char"..plrIndex] = character
			task.spawn(function()
				if PlayerPair.UserId >= 0 then ApplyDescription(Humanoid.Parent, PlayerPair.UserId) end
				task.wait(0.5)

				task.spawn(function()
					local char1 = pair["Player1"].Character
					if not char1 then
						pair["Player1"].CharacterAppearanceLoaded:Wait()
					end
					local char2 = pair["Player2"].Character
					if not char2 then
						pair["Player2"].CharacterAppearanceLoaded:Wait()
					end
					local pairHumanoid = PlayerPair.Character:WaitForChild("Humanoid")
					local hrp1, hrp2 = char1:WaitForChild("HumanoidRootPart", 60), char2:WaitForChild("HumanoidRootPart", 60)
					local beam = hrp1:FindFirstChild(Beam.Name) or hrp2:FindFirstChild(Beam.Name)

					if not beam then
						local a1, a2 = Instance.new("Attachment"), Instance.new("Attachment")
						a1.Parent = hrp1
						a2.Parent = hrp2

						beam = Beam:Clone()
						beam.Attachment0 = a1
						beam.Attachment1 = a2

						beam.Parent = hrp1
					end

					local beamConnection = nil
					beamConnection = Humanoid:GetPropertyChangedSignal("MoveDirection"):Connect(function()
						while Humanoid.MoveDirection.Magnitude > 0 do
							if not (hrp1 and hrp2) then beamConnection:Disconnect() end
							local percentage = math.clamp((hrp1.Position - hrp2.Position).Magnitude/75, 0, 1)
							beam.Color = ColorSequence.new(Color3.fromRGB(255, 255, 255):Lerp(Color3.fromRGB(255, 0, 0), percentage))
							if percentage >= 0.85 and pair["LastDistanceReminderEpoch"] + 120 <= os.time() then
								pair["LastDistanceReminderEpoch"] = os.time()
								for i = 1, 2 do
									TutorialPopUp:FireClient(pair["Player"..i], "Stay close to your buddy so you can keep playing together, if you go too far, you’ll lose control!")
								end
							end
							task.wait(0.05)
						end
					end)
					
					local beamConnection2 = nil
					beamConnection2 = pairHumanoid:GetPropertyChangedSignal("MoveDirection"):Connect(function()
						while pairHumanoid.MoveDirection.Magnitude > 0 do
							if not (hrp1 and hrp2) then beamConnection2:Disconnect() end
							local percentage = math.clamp((hrp1.Position - hrp2.Position).Magnitude/75, 0, 1)
							beam.Color = ColorSequence.new(Color3.fromRGB(255, 255, 255):Lerp(Color3.fromRGB(255, 0, 0), percentage))
							if percentage >= 0.85 and pair["LastDistanceReminderEpoch"] + 120 <= os.time() then
								pair["LastDistanceReminderEpoch"] = os.time()
								for i = 1, 2 do
									TutorialPopUp:FireClient(pair["Player"..i], "Stay close to your buddy so you can keep playing together, if you go too far, you’ll lose control!")
								end
							end
							task.wait(0.05)
						end
					end)

					SwitchController(player, player:WaitForChild("EquippedSkin", 60).Value or "Basic Controller")
				end)

				if pair["Player1"].UserId == player.UserId then
					AddYouLabel:FireClient(player, character, Color3.fromRGB(0, 0, 255))
					CameraEvent:FireClient(pair["Player2"], character)
					CameraEvent:FireClient(player, pair["Player2"].Character)
					CharacterOutline.OutlineColor = Color3.fromRGB(0, 0, 255)
				elseif pair["Player2"].UserId == player.UserId then
					AddYouLabel:FireClient(player, character, Color3.fromRGB(255, 0, 0))
					CameraEvent:FireClient(pair["Player1"], character)
					CameraEvent:FireClient(player, pair["Player1"].Character)
					CharacterOutline.OutlineColor = Color3.fromRGB(255, 0, 0)
				end

				OutlineEvent:FireAllClients(CharacterOutline, false)
				for i = 1, 2 do
					OutlineEvent:FireClient(pair["Player"..i], CharacterOutline, true)
				end

				local Head = character:WaitForChild("Head", 60)

				local header = character:FindFirstChild("Header", 60)

				if header then 
					header:Destroy()
				end

				header = NameHeader:Clone()
				header.CFrame = Head.CFrame 
				header.Position += Vector3.new(0, 2.75, 0)
				header.Parent = character
				local Weld = Instance.new("WeldConstraint", header)
				Weld.Part0 = Head
				Weld.Part1 = header
				local HeaderGui = header:WaitForChild("HeaderGui", 60)
				local NameLabel = HeaderGui:WaitForChild("NameLabel", 60)
				NameLabel.Text = '<stroke color="#000000" joins="miter" thickness="2" transparency="0">'..PlayerPair.Name.."</stroke>"

				local trail = character:FindFirstChild(VIPTrail.Name)

				if trail then 
					trail:Destroy()
				end

				trail = VIPTrail:Clone()
				trail.CFrame = HumanoidRootPart.CFrame
				trail.Parent = character
				local Weld = Instance.new("WeldConstraint")
				Weld.Parent = trail
				Weld.Part0 = HumanoidRootPart
				Weld.Part1 = trail

				local GroupTag = GroupTags[GroupRoles[PlayerPair.UserId]]
				task.wait(0.25)
				local trailEffect = trail:FindFirstChild("Trail")
				if trailEffect then
					trailEffect.Enabled = VIP.Value
				end
				if GroupTag and VIP.Value then
					local VIPLabel = TagLabel:Clone()
					VIPLabel.Parent = HeaderGui
					VIPLabel.Position = UDim2.new(0.5, 0, 0.65, 0)
					VIPLabel.Text = '<stroke color="#000000" joins="miter" thickness="2" transparency="0">'..FormMessage({["Colour"] = Color3.fromRGB(255, 179, 0):ToHex(); ["Text"] = " [👑 VIP]"})..'</stroke>'
					local GroupLabel = TagLabel:Clone()
					GroupLabel.Parent = HeaderGui
					GroupLabel.Position = UDim2.new(0.5, 0, 0.75, 0)
					GroupLabel.Text = '<stroke color="#000000" joins="miter" thickness="2" transparency="0">'..FormMessage({["Colour"] = GroupTag["Colour"]:ToHex(); ["Text"] = GroupTag["Tag"]})..'</stroke>'
				elseif VIP.Value then
					local VIPLabel = TagLabel:Clone()
					VIPLabel.Parent = HeaderGui
					VIPLabel.Position = UDim2.new(0.5, 0, 0.75, 0)
					VIPLabel.Text = '<stroke color="#000000" joins="miter" thickness="2" transparency="0">'..FormMessage({["Colour"] = Color3.fromRGB(255, 179, 0):ToHex(); ["Text"] = " [👑 VIP]"})..'</stroke>'
				elseif GroupTag then
					local GroupLabel = TagLabel:Clone()
					GroupLabel.Parent = HeaderGui
					GroupLabel.Position = UDim2.new(0.5, 0, 0.75, 0)
					GroupLabel.Text = '<stroke color="#000000" joins="miter" thickness="2" transparency="0">'..FormMessage({["Colour"] = GroupTag["Colour"]:ToHex(); ["Text"] = GroupTag["Tag"]})..'</stroke>'
				end
			end)

			task.wait(1)

			ResetPair(pair)
		else			
			local header = character:FindFirstChild("Header")

			if header then 
				header:Destroy()
			end

			header = NameHeader:Clone()
			header.CFrame = Head.CFrame 
			header.Position += Vector3.new(0, 2.75, 0)
			header.Parent = character
			local Weld = Instance.new("WeldConstraint")
			Weld.Parent = header
			Weld.Part0 = Head
			Weld.Part1 = header
			local HeaderGui = header:WaitForChild("HeaderGui", 60)
			local NameLabel = HeaderGui:WaitForChild("NameLabel", 60)
			NameLabel.Text = '<stroke color="#000000" joins="miter" thickness="2" transparency="0">'..player.Name.."</stroke>"

			local trail = character:FindFirstChild("VIPTrail")

			if trail then 
				trail:Destroy()
			end

			trail = VIPTrail:Clone()
			trail.CFrame = HumanoidRootPart.CFrame
			trail.Parent = character
			local Weld = Instance.new("WeldConstraint")
			Weld.Parent = trail
			Weld.Part0 = HumanoidRootPart
			Weld.Part1 = trail
			if GroupRoles[player.UserId] == nil then
				local s, e = pcall(function()
					GroupRoles[player.UserId] = player:GetRoleInGroup(GroupID)	
				end)
				if e then
					warn(e)
				end
			end
			local GroupTag = GroupTags[GroupRoles[player.UserId]]

			task.wait(0.25)
			trail:WaitForChild("Trail", 60).Enabled = VIP.Value
			if GroupTag and VIP.Value then
				local VIPLabel = TagLabel:Clone()
				VIPLabel.Parent = HeaderGui
				VIPLabel.Position = UDim2.new(0.5, 0, 0.65, 0)
				VIPLabel.Text = '<stroke color="#000000" joins="miter" thickness="2" transparency="0">'..FormMessage({["Colour"] = Color3.fromRGB(255, 179, 0):ToHex(); ["Text"] = " [👑 VIP]"})..'</stroke>'
				local GroupLabel = TagLabel:Clone()
				GroupLabel.Parent = HeaderGui
				GroupLabel.Position = UDim2.new(0.5, 0, 0.75, 0)
				GroupLabel.Text = '<stroke color="#000000" joins="miter" thickness="2" transparency="0">'..FormMessage({["Colour"] = GroupTag["Colour"]:ToHex(); ["Text"] = GroupTag["Tag"]})..'</stroke>'
			elseif VIP.Value then
				local VIPLabel = TagLabel:Clone()
				VIPLabel.Parent = HeaderGui
				VIPLabel.Position = UDim2.new(0.5, 0, 0.75, 0)
				VIPLabel.Text = '<stroke color="#000000" joins="miter" thickness="2" transparency="0">'..FormMessage({["Colour"] = Color3.fromRGB(255, 179, 0):ToHex(); ["Text"] = " [👑 VIP]"})..'</stroke>'
			elseif GroupTag then
				local GroupLabel = TagLabel:Clone()
				GroupLabel.Parent = HeaderGui
				GroupLabel.Position = UDim2.new(0.5, 0, 0.75, 0)
				GroupLabel.Text = '<stroke color="#000000" joins="miter" thickness="2" transparency="0">'..FormMessage({["Colour"] = GroupTag["Colour"]:ToHex(); ["Text"] = GroupTag["Tag"]})..'</stroke>'
			end
		end
	end

	table.insert(PlayerConnections[player.UserId], player.CharacterAppearanceLoaded:Connect(function(character)
		AddTemplates(character)
	end))
	
	if player.Character then
		AddTemplates(player.Character)
	else
		player.CharacterAppearanceLoaded:Wait()
		task.wait(0.5)
		AddTemplates(player.Character)
	end
end)

players.PlayerRemoving:Connect(function(player)	
	SaveGameSave(player)

	local pair = player:WaitForChild("Pair", 60)

	if pair.Value then
		NotifyEvent:FireClient(pair.Value, "Pair abandoned!", false)
		pair.Value:WaitForChild("Pair", 60).Value = nil
		PairCount.Value -= 1 
		task.spawn(function()
			task.wait(1)
			PairCount.Value = #Pairs
		end)
	else
		for _, Chamber in pairs(Chambers:GetChildren()) do
			local Player1Value = Chamber:FindFirstChild("Player1") :: ObjectValue
			local Player2Value = Chamber:FindFirstChild("Player2") :: ObjectValue
			
			if Player1Value and Player1Value.Value == player then
				Player1Value.Value = nil
			elseif Player2Value and Player2Value.Value == player then
				Player2Value.Value = nil		
			end
		end
	end
	
	GroupRoles[player.UserId] = nil
	
	for _, connection in PlayerConnections[player.UserId] do
		connection:Disconnect()
		connection = nil
	end
	PlayerConnections[player.UserId] = nil
	PlayerWorlds[player.UserId] = nil
end)

local function HandleChamber(Chamber: Instance)
	if Chamber:IsA("Model") then
		local Chamber1 = Chamber:WaitForChild("Chamber1", 5)
		local Chamber2 = Chamber:WaitForChild("Chamber2", 5)

		if Chamber1 and Chamber1:IsA("BasePart") and Chamber2 and Chamber2:IsA("BasePart") then
			local Player1Value = Instance.new("ObjectValue", Chamber)
			Player1Value.Name = "Player1"
			local Player2Value = Instance.new("ObjectValue", Chamber)
			Player2Value.Name = "Player2"

			local function Pair()
				if Player1Value.Value and Player1Value.Value:IsA("Player") and Player2Value.Value and Player2Value.Value:IsA("Player") then								
					for Time = 10, 1, -1 do
						if Player1Value.Value == nil then
							if Player2Value.Value then
								NotifyEvent:FireClient(Player2Value.Value, "Player 2 left.", false)
							end
							break
						end
						if Player2Value.Value == nil then
							if Player1Value.Value then
								NotifyEvent:FireClient(Player1Value.Value, "Player 1 left.", false)
							end
							break
						end

						for _, PairingPlayer in pairs({ Player1Value.Value, Player2Value.Value }) do
							NotifyEvent:FireClient(PairingPlayer, tostring(Time).." seconds left for pairing...", "Invite")
						end

						task.wait(1)
					end

					if Player1Value.Value and Player1Value.Value:IsA("Player") and Player2Value.Value and Player2Value.Value:IsA("Player") then
						for _, PairingPlayer in pairs({ Player1Value.Value, Player2Value.Value }) do
							NotifyEvent:FireClient(PairingPlayer, "Paired!", true)

							local PairingHumanoidRootPart = PairingPlayer.Character and PairingPlayer.Character:FindFirstChild("HumanoidRootPart") :: BasePart
							if PairingHumanoidRootPart and PairingHumanoidRootPart:IsA("BasePart") then
								PairingHumanoidRootPart.Anchored = false
							end
						end

						PairTogether(Player1Value.Value, Player2Value.Value)

						Player1Value.Value = nil
						Player2Value.Value = nil
					end
				end
			end

			Player1Value.Changed:Connect(Pair)
			Player2Value.Changed:Connect(Pair)

			for _, ChamberPart in pairs(Chamber:GetChildren()) do
				local Debounce: boolean = false

				if ChamberPart:IsA("BasePart") then
					ChamberPart.Touched:Connect(function(Hit)
						if Debounce or (Player1Value.Value and Player1Value.Value:IsA("Player") and Player2Value.Value and Player2Value.Value:IsA("Player")) then
							return
						end

						local Character = Hit.Parent
						local Humanoid = Character:FindFirstChild("Humanoid") :: Humanoid
						local HumanoidRootPart = Character:FindFirstChild("HumanoidRootPart") :: BasePart

						local Player = players:GetPlayerFromCharacter(Character)

						if Character:IsA("Model") and Humanoid and Humanoid:IsA("Humanoid") and Humanoid.Health > 0 and HumanoidRootPart and HumanoidRootPart:IsA("BasePart") and Player and Player ~= Player1Value.Value and Player ~= Player2Value.Value then
							local existingIndex, existingPair = FindPairByUserId(Player.UserId)
							if existingPair then
								if existingPair["Player1"] == nil or existingPair["Player2"] == nil then
									warn("Existing pair!!!")
									table.remove(Pairs, existingIndex)
									PairCount = #Pairs
								else
									return
								end
							end
							
							Debounce = true

							Humanoid.JumpPower = 0
							Humanoid.WalkSpeed = 0

							Humanoid.Died:Once(function()
								if Player1Value.Value == Player then
									Player1Value.Value = nil
								elseif Player2Value.Value == Player then
									Player2Value.Value = nil
								end
							end)

							local CharacterOutline = Character:FindFirstChild("CharacterOutline") or CharacterOutlineTemplate:Clone()

							if Player1Value.Value == nil then
								Player1Value.Value = Player
								HumanoidRootPart.CFrame = Chamber1.CFrame * CFrame.Angles(0, math.rad(90), 0)
								CharacterOutline.OutlineColor = Color3.fromRGB(255, 0, 0)
							elseif Player2Value.Value == nil then
								Player2Value.Value = Player
								HumanoidRootPart.CFrame = Chamber2.CFrame * CFrame.Angles(0, math.rad(90), 0)
								CharacterOutline.OutlineColor = Color3.fromRGB(0, 0, 255)
							end

							CharacterOutline.Parent = Character

							OutlineEvent:FireAllClients(CharacterOutline, true)

							NotifyEvent:FireClient(Player, "Waiting to pair...", "Invite")

							task.spawn(function()
								task.wait(0.1)
								if Player1Value.Value == Player or Player2Value.Value == Player then
									HumanoidRootPart.Anchored = true
								end
								Humanoid.WalkSpeed = 16
								Humanoid.JumpPower = 50
							end)
							task.wait(1)

							Debounce = false
						end
					end)
				end
			end
		else
			warn("Could not find chamber 1 or chamber 2")
		end
	end
end

for _, Chamber in pairs(Chambers:GetChildren()) do
	HandleChamber(Chamber)
end
Chambers.ChildAdded:Connect(HandleChamber)

for _, area in TutorialAreas:GetChildren() do
	area.Touched:Connect(function(hit)
		local character = hit.Parent
		if not character then return end
		local player = players:GetPlayerFromCharacter(character)
		if not (player and player:WaitForChild("Pair", 60).Value) then return end
		local index, pair = FindPairByUserId(player.UserId)
		if not pair then return end
		TutorialEventB:Fire(player, area:GetAttribute("TutorialPart"))
	end)
end

for name, map in pairs(Maps) do
	local checkpoints = map:WaitForChild("Checkpoints")
	local water = map:WaitForChild("Water")
	local WinPart = map:WaitForChild("Map"):WaitForChild("WinPart")

	WinPart.Touched:Connect(function(hit)
		local character = hit.Parent
		if not character then return end

		local player = players:GetPlayerFromCharacter(character)
		if not (player and player:WaitForChild("Pair", 60).Value) then return end

		local index, pair = FindPairByUserId(player.UserId)
		if not pair then return end

		if pair["World"] ~= name then return end

		local NewWorld = WorldOrder[table.find(WorldOrder, name)+1]
		if not NewWorld then 
			NewWorld = "Grasslands"	
		end

		local duration = math.floor((os.clock() - pair["WorldStart"])*10000)/10000
		Pairs[index]["WorldStart"] = os.clock()

		local MapBadgeId = MapBadges[map.Name]

		for i = 1, 2 do
			local plr = pair["Player"..i]
			if not PlayerWorlds[plr.UserId] then
				PlayerWorlds[plr.UserId] = {}
				for _, worldName in WorldOrder do
					table.insert(PlayerWorlds[plr.UserId], worldName)
					if worldName == NewWorld then
						break
					end
				end
			end
			if not table.find(PlayerWorlds[plr.UserId], NewWorld) then
				table.insert(PlayerWorlds[plr.UserId], NewWorld)
			end

			local TimeValue = plr:WaitForChild("TimeFolder", 60):FindFirstChild(map.Name)
			if TimeValue and TimeValue.Value/10000 > duration then
				TimeValue.Value = duration*10000
			end
			
			local multiplier = 1
			if plr:WaitForChild("Gamepasses", 60):WaitForChild("VIP", 60).Value then
				multiplier = 1.5
			end
			plr:WaitForChild("Coins", 60).Value += 75*multiplier

			plr.Team = Teams:FindFirstChild(NewWorld)
			local SpawnPart = Maps[NewWorld]:WaitForChild("Map"):WaitForChild("StartTp")
			plr.Character:WaitForChild("HumanoidRootPart", 60).CFrame = SpawnPart.CFrame

			plr:WaitForChild("leaderstats", 60):WaitForChild("Wins", 60).Value += 1
			ChangeWorld:FireClient(plr, NewWorld)
			DeathEvent:FireClient(plr)

			plr:WaitForChild("World", 60).Value = NewWorld

			Pairs[index]["World"] = NewWorld
			Pairs[index]["Checkpoint"] = 0

			UpdatePercentage:FireClient(plr, pair)
			
			if MapBadgeId and not BadgeService:UserHasBadgeAsync(plr.UserId, MapBadgeId) then
				BadgeService:AwardBadge(plr.UserId, MapBadgeId)
			end
		end

		if not NewWorld then return end
	end)

	water.Touched:Connect(function(hit)
		local character = hit.Parent
		if not character then return end
		local player = players:GetPlayerFromCharacter(character)
		if not (player and player:WaitForChild("Pair", 60).Value) then return end
		if Ragdoll.IsRagdolled(character:WaitForChild("Humanoid", 60)) then return end
		local index, pair = FindPairByUserId(player.UserId)
		if not pair then return end
		if pair["Resetting"] then return end
		ResetPair(pair)
	end)

	for _, checkpoint in checkpoints:GetChildren() do
		task.spawn(function()
			local HitPart = checkpoint:WaitForChild("HitPart", 9e9)
			HitPart.Touched:Connect(function(hit)
				local character = hit.Parent
				if not character then return end
				local player = players:GetPlayerFromCharacter(character)
				if not player then return end
				local pairValue = player:WaitForChild("Pair", 60)
				if not (pairValue and pairValue.Value) then return end
				local index, pair = FindPairByUserId(player.UserId)
				if not pair then return end
				local CheckpointIndex = tonumber(checkpoint.Name)
				if not CheckpointIndex or CheckpointIndex <= pair["Checkpoint"] then return end
				if pair["Player1"] == player then
					pair["Player1CheckpointObject"]  = checkpoint
					if pair["Player2CheckpointObject"] ~= checkpoint then
						WaitingEvent:FireClient(player, true, pair["Player2"].Name)
						return
					end
				elseif pair["Player2"] == player then
					pair["Player2CheckpointObject"]  = checkpoint
					if pair["Player1CheckpointObject"] ~= checkpoint then
						WaitingEvent:FireClient(player, true, pair["Player1"].Name)
						return
					end
				end
				pair["Checkpoint"] = CheckpointIndex
				for i = 1, 2 do
					local IndexPlayer = pair["Player"..i]
					local multiplier = 1
					if IndexPlayer:WaitForChild("Gamepasses", 60):WaitForChild("VIP", 60).Value then
						multiplier = 1.5
					end
					IndexPlayer:WaitForChild("Coins", 60).Value += 25*multiplier
					AnalyticsService:LogFunnelStepEvent(
						IndexPlayer,
						pair["World"],
						funnelSessionId,
						1,
						pair["Checkpoint"]
					)
					local step = 1
					for index, world in WorldOrder do
						local currentWorldIndex = table.find(WorldOrder, pair["World"])
						local checkpoints1 = Maps[pair["World"]]:WaitForChild("Checkpoints"):GetChildren()
						if index > currentWorldIndex then
							continue
						elseif index == currentWorldIndex then
							step += CheckpointIndex
						elseif index < currentWorldIndex then
							step += #checkpoints1		
						end
					end
					AnalyticsService:LogOnboardingFunnelStepEvent(
						IndexPlayer,
						step,
						pair["World"].." "..pair["Checkpoint"]
					)
					if CheckpointIndex == 1 then
						TutorialPopUp:FireClient(pair["Player"..i], "You reached your first checkpoint! Keep going!")
					end
					WaitingEvent:FireClient(IndexPlayer, false)
					ClaimCheckpoint:FireClient(IndexPlayer, pair)
				end
			end)

			HitPart.TouchEnded:Connect(function(hit)
				local character = hit.Parent
				if not character then return end
				local player = players:GetPlayerFromCharacter(character)
				if not player then return end
				local pairValue = player:WaitForChild("Pair", 60)
				if not (pairValue and pairValue.Value) then return end
				task.wait(0.25)
				local TouchingParts = GetTouchingParts(HitPart)
				for _, part in TouchingParts do
					if part.Parent == character then
						return
					end
				end
				local index, pair = FindPairByUserId(player.UserId)
				if not pair then return end
				WaitingEvent:FireClient(player, false)
				for i = 1, 2 do
					if pair["Player"..i] == player then
						pair["Player"..i.."CheckpointObject"]  = nil
					end
				end
			end)
		end)
	end
	
	local hitbox = LobbyHitboxes:FindFirstChild(name)
	if hitbox then
		local function GetTouchingParts()
			local connection = hitbox.Touched:Connect(function() end)
			local results = hitbox:GetTouchingParts()
			connection:Disconnect()
			return results
		end
		hitbox.Touched:Connect(function(hit)
			local character = hit.Parent
			if not character then return end

			local player = players:GetPlayerFromCharacter(character)
			if not player then return end
			local PairValue = player:WaitForChild("Pair", 60)
			if not (PairValue and PairValue.Value) then return end

			local index, pair = FindPairByUserId(player.UserId)
			if not pair then return end
			
			task.wait(2)
			if table.find(GetTouchingParts(), hit) then
				ResetPair(pair)
			end
		end)
	end
end

