local TweenService = game:GetService("TweenService")
local Lightning = game:GetService("Lighting")
local SoundService = game:GetService("SoundService")
local players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")

local player = players.LocalPlayer

local RemoteEvents = ReplicatedStorage:WaitForChild("RemoteEvents")
local PairEvent = RemoteEvents:WaitForChild("PairEvent")
local CameraEvent = RemoteEvents:WaitForChild("CameraEvent")
local OutlineEvent = RemoteEvents:WaitForChild("OutlineEvent")
local LeavePairEvent = RemoteEvents:WaitForChild("LeavePairEvent")
local NotifyEvent = RemoteEvents:WaitForChild("NotifyEvent")
local ChangeWorld = RemoteEvents:WaitForChild("ChangeWorld")
local AddYouLabel = RemoteEvents:WaitForChild("AddYouLabel")

local Templates = ReplicatedStorage:WaitForChild("Templates")

local RedArrowBeamTemplate = Templates:WaitForChild("RedArrowBeam")
local RedArrowGuiTemplate = Templates:WaitForChild("RedArrowGui")
local YouPart = Templates:WaitForChild("YouPart")

local RemoteFunctions = ReplicatedStorage:WaitForChild("RemoteFunctions")
local GetPair = RemoteFunctions:WaitForChild("GetPair")

local Camera = workspace:WaitForChild("Camera")

local PairCount = workspace:WaitForChild("PairCount")
local Chambers = workspace:WaitForChild("Chambers")

local MainFrame = script.Parent

local LeaveChamberButton = MainFrame:WaitForChild("Leave")

local Progress = script.Parent.Parent.Parent:WaitForChild("Main"):WaitForChild("TopDisplays"):WaitForChild("ProgressBar")

local PairBackground = MainFrame.Parent:WaitForChild("PairingGame")
local LeaveButton = PairBackground:WaitForChild("Leave")
local Player1Avatar = PairBackground:WaitForChild("Player1")
local Player2Avatar = PairBackground:WaitForChild("Player2")

local NotificationLabel = MainFrame:WaitForChild("NotificationLabel")
local NotificationStroke = NotificationLabel:WaitForChild("UIStroke")

local NotificationSFX = {
	[true] = NotificationLabel:WaitForChild("PositiveSFX");
	[false] = NotificationLabel:WaitForChild("NegativeSFX");
	["Invite"] = NotificationLabel:WaitForChild("InviteSFX")
}

local CurrentRequester = nil
local LastNotification = os.clock()

local function Notify(message, positive)
	LastNotification = os.clock()
	NotificationSFX[positive]:Play()
	local emoji = ""
	if positive == true then
		NotificationLabel.TextColor3 = Color3.fromRGB(21, 255, 0)
		emoji = "🎉"
	elseif positive == false then
		NotificationLabel.TextColor3 = Color3.fromRGB(255, 0, 0)
		emoji = "💔"
	elseif positive == "Invite" then
		NotificationLabel.TextColor3 = Color3.fromRGB(255, 255, 255)
		emoji = "🕒"
	end
	NotificationLabel.Text = message.." "..emoji
	NotificationLabel.TextTransparency = 0
	NotificationLabel.Visible = true
	TweenService:Create(NotificationLabel, TweenInfo.new(0.25, Enum.EasingStyle.Back), {Position = UDim2.new(0.308, 0, 0.6, 0)}):Play()
	task.wait(3)
	if os.clock() > LastNotification+2.5 then
		TweenService:Create(NotificationLabel, TweenInfo.new(0.5), {TextTransparency = 1}):Play()
		TweenService:Create(NotificationLabel, TweenInfo.new(0.5, Enum.EasingStyle.Back, Enum.EasingDirection.Out), {Position = UDim2.new(0.308, 0, 1.1, 0)}):Play()	
	end
end

CameraEvent.OnClientEvent:Connect(function(NewSubject)
	Camera.CameraSubject = NewSubject
end)

OutlineEvent.OnClientEvent:Connect(function(outline, value)
	if outline == nil then return end
	outline.Enabled = value
end)

local RedArrowBeam: Beam?
local RedArrowGui: BillboardGui? = nil
PairEvent.OnClientEvent:Connect(function(pair)
	if pair then
		LeaveChamberButton.Visible = false
		if RedArrowBeam then
			RedArrowBeam.Enabled = false
		end
		if RedArrowGui then
			RedArrowGui.Enabled = false
		end
		PairBackground.Visible = true
		Progress.Visible = true
		Player1Avatar.Image = "https://www.roblox.com/headshot-thumbnail/image?userId="..player.UserId.."&width=420&height=420&format=png"
		Player2Avatar.Image = "https://www.roblox.com/headshot-thumbnail/image?userId="..pair.UserId.."&width=420&height=420&format=png"
	else
		if RedArrowBeam then
			RedArrowBeam.Enabled = true
		end
		if RedArrowGui then
			RedArrowGui.Enabled = true
		end
		PairBackground.Visible = false
		Progress.Visible = false
	end
end)

ChangeWorld.OnClientEvent:Connect(function(world)
	local NewLightningFolder = Lightning:FindFirstChild(world)
	if not NewLightningFolder then return end

	for _, object in Lightning:GetChildren() do
		if not object:IsA("Folder") then 
			object:Destroy() 
		end
	end

	for _, object in NewLightningFolder:GetChildren() do
		object:Clone().Parent = Lightning
	end

	local newMusic = SoundService:WaitForChild(world, 60)
	if newMusic then
		for _, music in SoundService:GetDescendants() do
			if not music:IsA("Sound") then continue end
			music:Stop()
		end
		newMusic:Play()
	end
end)

NotifyEvent.OnClientEvent:Connect(Notify)

NotificationLabel:GetPropertyChangedSignal("TextTransparency"):Connect(function()
	NotificationStroke.Transparency = NotificationLabel.TextTransparency
end)

local function LeavePair()
	LeavePairEvent:FireServer()
	Notify("Pair abandoned!", false)
	PairBackground.Visible = false
end

LeaveButton.MouseButton1Click:Connect(LeavePair)
LeaveChamberButton.MouseButton1Click:Connect(LeavePair)

local ValueChange1: RBXScriptConnection?
local ValueChange2: RBXScriptConnection?
local Heartbeat: RBXScriptConnection?
local function CharacterAdded(Character: Model)
	if ValueChange1 then
		ValueChange1:Disconnect()
	end
	if ValueChange2 then
		ValueChange2:Disconnect()
	end
	if Heartbeat then
		Heartbeat:Disconnect()
	end
	if RedArrowGui then
		RedArrowGui:Destroy()
	end
	RedArrowGui = RedArrowGuiTemplate:Clone() 
	local HumanoidRootPart = Character:WaitForChild("HumanoidRootPart") :: BasePart
	RedArrowBeam = RedArrowBeamTemplate:Clone()
	local Attachment0 = Instance.new("Attachment")
	Attachment0.Name = "RedArrowBeamAttachment0"
	Attachment0.Orientation = Vector3.new(90, 0, 180)
	Attachment0.Parent = HumanoidRootPart
	RedArrowBeam.Attachment0 = Attachment0
	local Attachment1 = Instance.new("Attachment")
	Attachment1.Name = "RedArrowBeamAttachment1"
	Attachment1.Orientation = Vector3.new(90, 0, 180)
	local AvailableGlasses = {} :: { BasePart }
	local SinglePlayerGlasses = {} :: { BasePart }
	for _, Chamber in pairs(Chambers:GetChildren()) do
		if Chamber:IsA("Model") then
			task.spawn(function()
				local Player1Value = Chamber:WaitForChild("Player1") :: ObjectValue
				local Player2Value = Chamber:WaitForChild("Player2") :: ObjectValue

				local Glass1 = Chamber:WaitForChild("Glass1", math.huge) :: BasePart
				local Glass2 = Chamber:WaitForChild("Glass2", math.huge) :: BasePart

				if not Player1Value.Value then
					table.insert(AvailableGlasses, Glass1)
					if Player2Value.Value then
						table.insert(SinglePlayerGlasses, Glass1)
					end
				end
				if not Player2Value.Value then
					table.insert(AvailableGlasses, Glass2)
					if Player1Value.Value then
						table.insert(SinglePlayerGlasses, Glass2)
					end
				end
				ValueChange1 = Player1Value.Changed:Connect(function(Value)
					if Value then
						local Index1, Index2 = table.find(AvailableGlasses, Glass1), table.find(SinglePlayerGlasses, Glass1)
						if Index1 then
							table.remove(AvailableGlasses, Index1)
						end
						if Index2 then
							table.remove(SinglePlayerGlasses, Index2)
						end
						if not (Player2Value.Value or table.find(SinglePlayerGlasses, Glass2)) then
							table.insert(SinglePlayerGlasses, Glass2)
						end
					else
						table.insert(AvailableGlasses, Glass1)
						if not Player2Value.Value then
							local index = table.find(SinglePlayerGlasses, Glass2)
							if index then
								table.remove(SinglePlayerGlasses, index)
							end
						else
							local index = table.find(SinglePlayerGlasses, Glass1)
							if not index then
								table.insert(SinglePlayerGlasses, Glass1)
							end
						end
					end
				end)
				ValueChange2 = Player2Value.Changed:Connect(function(Value)
					if Value then
						local Index1, Index2, Index3 = table.find(AvailableGlasses, Glass2), table.find(SinglePlayerGlasses, Glass2), table.find(SinglePlayerGlasses, Glass1)
						if Index1 then
							table.remove(AvailableGlasses, Index1)
						end
						if Index2 then
							table.remove(SinglePlayerGlasses, Index2)
						end
						if not (Player1Value.Value or table.find(SinglePlayerGlasses, Glass1)) then
							table.insert(SinglePlayerGlasses, Glass1)
						end
					else
						table.insert(AvailableGlasses, Glass2)
						if not Player1Value.Value then
							local index = table.find(SinglePlayerGlasses, Glass1)
							if index then
								table.remove(SinglePlayerGlasses, index)
							end
						else
							local index = table.find(SinglePlayerGlasses, Glass2)
							if not index then
								table.insert(SinglePlayerGlasses, Glass2)
							end
						end
					end
				end)
			end)
		end
	end
	Heartbeat = RunService.Heartbeat:Connect(function()
		local ClosestGlass: BasePart = nil
		local array = nil
		if #SinglePlayerGlasses ~= 0 then
			array = SinglePlayerGlasses
		elseif #AvailableGlasses ~= 0 then
			array = AvailableGlasses
		end
		if array then
			for _, Glass in pairs(array) do
				if not ClosestGlass or (Glass.Position - HumanoidRootPart.Position).Magnitude < (ClosestGlass.Position - HumanoidRootPart.Position).Magnitude then
					ClosestGlass = Glass
				end
			end	
			Attachment1.Parent = ClosestGlass
			RedArrowGui.Parent = ClosestGlass
		end
	end)
	RedArrowBeam.Attachment1 = Attachment1
	local NotHasPair = player:FindFirstChild("Pair") == nil or player:FindFirstChild("Pair").Value == nil
	RedArrowBeam.Enabled = NotHasPair
	RedArrowGui.Enabled = NotHasPair
	RedArrowBeam.Parent = HumanoidRootPart
end

if player.Character then
	CharacterAdded(player.Character)
end
player.CharacterAdded:Connect(CharacterAdded)

local function HandleChamber(Chamber: Instance)
	if Chamber:IsA("Model") then
		local Player1Value = Chamber:WaitForChild("Player1") :: ObjectValue
		local Player2Value = Chamber:WaitForChild("Player2") :: ObjectValue

		local Player1 = Player1Value.Value :: Player?
		local Player2 = Player2Value.Value :: Player?

		Player1Value.Changed:Connect(function(NewValue)
			if NewValue == player then
				LeaveChamberButton.Visible = true
				if RedArrowBeam then
					RedArrowBeam.Enabled = false
				end
				if RedArrowGui then
					RedArrowGui.Enabled = false
				end
			elseif Player1 == player then
				LeaveChamberButton.Visible = false
				local Pair = player:FindFirstChild("Pair")
				if Pair == nil or Pair.Value == nil then
					if RedArrowBeam then
						RedArrowBeam.Enabled = true
					end
					if RedArrowGui then
						RedArrowGui.Enabled = true
					end
				end
			end
			Player1 = NewValue :: Player?
		end)
		Player2Value.Changed:Connect(function(NewValue)
			if NewValue == player then
				LeaveChamberButton.Visible = true
				if RedArrowBeam then
					RedArrowBeam.Enabled = false
				end
				if RedArrowGui then
					RedArrowGui.Enabled = false
				end
			elseif Player2 == player then
				LeaveChamberButton.Visible = false
				local Pair = player:FindFirstChild("Pair")
				if Pair == nil or Pair.Value == nil then
					if RedArrowBeam then
						RedArrowBeam.Enabled = true
					end
					if RedArrowGui then
						RedArrowGui.Enabled = true
					end
				end
			end
			Player2 = NewValue :: Player?
		end)
	end
end

for _, Chamber in pairs(Chambers:GetChildren()) do
	HandleChamber(Chamber)
end
Chambers.ChildAdded:Connect(HandleChamber)

AddYouLabel.OnClientEvent:Connect(function(character, colour, remove)
	local head = character:WaitForChild("Head")
	if remove then
		local part = head:FindFirstChild(YouPart.Name)
		if part then 
			part:Destroy()
		end
	else
		local NewYou = YouPart:Clone()
		local YouUI = NewYou:WaitForChild("YouUI")
		YouUI:WaitForChild("YouImage").ImageColor3 = colour
		YouUI:WaitForChild("YouLabel").TextColor3 = colour

		local weld = Instance.new("WeldConstraint", head)
		weld.Part0 = head
		NewYou.Position = head.Position + Vector3.new(0, 2.5, 0)
		NewYou.Parent = head
		weld.Part1 = NewYou
	end
end)
