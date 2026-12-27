-- EXCERPT from PairHandler (the full script is about 1,400 lines and also handles
-- saving, badges and VIP features, which are left out here).
-- "[...]" marks skipped code.

-- ===== Part 1: runs for each player when their pair is set =====
-- Swaps the cameras and gives each player their "YOU" marker colour.

		if pairPlayer then
			-- [...]
			local PairCharacter = pairPlayer.Character
			while not PairCharacter do
				PairCharacter = pairPlayer.Character
				task.wait()
			end
			CameraEvent:FireClient(player, PairCharacter)
			-- [...]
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
			-- [...]

-- ===== Part 2: the pairing countdown when both chambers are full =====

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
