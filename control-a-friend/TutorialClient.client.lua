local AvatarEditorService = game:GetService("AvatarEditorService")
local ReplicatedStorage = game:GetService("ReplicatedStorage")

local RemoteEvents = ReplicatedStorage:WaitForChild("RemoteEvents")
local TutorialEvent = RemoteEvents:WaitForChild("TutorialEvent")
local TutorialPopUp = RemoteEvents:WaitForChild("TutorialPopUp")

local background = script.Parent

local SkipButton = background:WaitForChild("Skip")
local CustomLabel = background:WaitForChild("Custom")

local TutorialSteps = {
	[0] = {
		["Description"] = background:WaitForChild("Step0");
		["Completed"] = false;
	};
	[1] = {
		["Description"] = background:WaitForChild("Step1");
		["Completed"] = false;
	};
	[2] = {
		["Description"] = background:WaitForChild("Step2");
		["Completed"] = false;
	};
	[3] = {
		["Description"] = background:WaitForChild("Step3");
		["Completed"] = false;
	};
	[4] = {
		["Description"] = background:WaitForChild("Step4");
		["Completed"] = false;
	};
}

local currentStep = 0

local tutorialActive = false

SkipButton.MouseButton1Click:Connect(function()
	TutorialEvent:FireServer("END")
end)

TutorialEvent.OnClientEvent:Connect(function(request, tutorial)	
	if not request then return end
		
	if request == "START" then
		tutorialActive = true
		for _, step in TutorialSteps do
			step["Description"].Visible = false
			step["Completed"] = false
		end
		TutorialSteps[0]["Description"].Visible = true
		currentStep = 0
		background.Visible = true
	elseif request == "UPDATE" then		
		for _, step in TutorialSteps do
			step["Description"].Visible = false
		end
		currentStep = tutorial["Step"]
		for i = currentStep-1, 0, -1 do
			TutorialSteps[i]["Completed"] = true
		end
		if tutorial["Completed"] then
			TutorialSteps[tutorial["Step"]]["Completed"] = true
		end
		TutorialSteps[tutorial["Step"]]["Description"].Visible = true
		TutorialEvent:FireServer("NEXT")
	elseif request == "END" then
		tutorialActive = false
		AvatarEditorService:PromptSetFavorite(71277396495701, Enum.AvatarItemType.Asset, true)
		currentStep = 0
		background.Visible = false
	end
end)

TutorialPopUp.OnClientEvent:Connect(function(message)
	SkipButton.Visible = false
	background.Visible = true
	
	local oldText = nil
	for _, info in TutorialSteps do
		if info["Description"].Visible then
			oldText = info["Description"]
			break
		end
	end
	if oldText then
		oldText.Visible = false
	end
	CustomLabel.Text = message
	CustomLabel.Visible = true
	task.wait(5)
	background.Visible = tutorialActive
	if SkipButton then
		SkipButton.Visible = true
	end
	CustomLabel.Visible = false
	if oldText then
		oldText.Visible = true
	end
end)