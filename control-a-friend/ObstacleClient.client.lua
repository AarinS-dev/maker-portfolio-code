local TweenService = game:GetService("TweenService")
local players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")

local player = players.LocalPlayer

local RemoteEvents = ReplicatedStorage:WaitForChild("RemoteEvents")
local ObstacleEvent = RemoteEvents:WaitForChild("ObstacleEvent")

local PressingButtons = {}

ObstacleEvent.OnClientEvent:Connect(function(category, object, data)
	if category == "Fade" then
		if object:GetAttribute("Debounce") then return end
		object:SetAttribute("Debounce", true)
		local FadeOutTween = TweenService:Create(object, TweenInfo.new(2.5), {Transparency = 1})
		FadeOutTween:Play()
		FadeOutTween.Completed:Wait()
		object.CanCollide = false
		task.wait(1)
		object.CanCollide = true
		object.Transparency = 0
		object:SetAttribute("Debounce", false)
	elseif category == "Button" then
		if not PressingButtons[data["Index"]] then
			PressingButtons[data["Index"]] = {}
		end
		if data["Action"] == "Press" then
			if table.find(PressingButtons[data["Index"]], object) then return end
			table.insert(PressingButtons[data["Index"]], object)
			object.Material = Enum.Material.Neon
			local objectPosition = object.Position
			TweenService:Create(object, TweenInfo.new(0.25), {Position = Vector3.new(objectPosition.X, data["Height"]-0.5, objectPosition.Z)}):Play()
			if #PressingButtons[data["Index"]] == 2 then
				local bridge = data["Bridge"]
				local TimerLabel = bridge:WaitForChild("TimerPart"):WaitForChild("TimerUI"):WaitForChild("TimerLabel")
				local UnlockTime = os.time()
				bridge:SetAttribute("UnlockEpoch", UnlockTime)
				bridge.CanCollide = true
				bridge.Transparency = 0	
				local t = 30
				TimerLabel.Visible = true
				while bridge:GetAttribute("UnlockEpoch") == UnlockTime and t >= 0.1 do
					TimerLabel.Text = string.format("%.1f", t)
					t -= 0.1
					task.wait(0.1)
				end
				if bridge:GetAttribute("UnlockEpoch") ~= UnlockTime then return end
				TimerLabel.Visible = false
				bridge.CanCollide = false
				bridge.Transparency = 0.5
			end
		elseif data["Action"] == "Unpress" then
			local index = table.find(PressingButtons[data["Index"]], object)
			if not index then return end
			table.remove(PressingButtons[data["Index"]], index)
			object.Material = Enum.Material.SmoothPlastic
			local objectPosition = object.Position
			TweenService:Create(object, TweenInfo.new(0.1), {Position = Vector3.new(objectPosition.X, data["Height"], objectPosition.Z)}):Play()
		--[[	
		elseif data["Action"] == "Unlock" then
			local UnlockTime = os.time()
			object:SetAttribute("UnlockEpoch", UnlockTime)
			object.CanCollide = true
			object.Transparency = 0	
			task.wait(30)
			if object:GetAttribute("UnlockEpoch") ~= UnlockTime then return end
			object.CanCollide = false
			object.Transparency = 0.5
		end
		--]]
		end
	end
end)