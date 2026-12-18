using System.Collections.Generic;
using Unity.Android.Gradle.Manifest;
using UnityEngine;
using UnityEngine.TextCore.Text;
using static Character;
public static class Animations
{
    public const int Idle = 0;
    public const int WalkBack = 1;
    public const int WalkForward = 2;
    public const int JumpStraight = 3;
    public const int JumpForward = 4;
    public const int JumpBack = 5;
    public const int Crouch = 6;
    public const int CrouchBlock = 7;
    public const int DashForward = 8;
    public const int DashBackward = 9;
    public const int GetHitUp = 10;
    public const int GetHitDown = 11;
    public const int GetHitCrouch = 12;
    public const int GetHitAir = 13;
    public const int KnockdownRec = 14;
    public const int BlockHigh = 15;
    public const int BlockLow = 16;
    public const int Light = 17;
    public const int Medium = 18;
    public const int Heavy = 19;
    public const int LightCrouch = 20;
    public const int MediumCrouch = 21;
    public const int HeavyCrouch = 22;
    public const int JumpLight = 23;
    public const int JumpMedium = 24;
    public const int JumpHeavy = 25;
    public const int ThrowHit = 26;
    public const int InfiniteHitstun = 27;
    public const int ThrowMiss = 28;
}
public enum Motion
{
	None,
	QuarterCircleForward,
	QuarterCircleBackward,
	ZMotionForward,
	ZMotionBackward
}
public class Simulation : MonoBehaviour
{
    public struct MovementInput
    {
        public int input;
        public int holdTime;
    }
    public struct ButtonInput
    {
        public bool buttonDown;
        public int holdTime;
    }
    public struct MovementAndButtonInput
    {
        public int movement;
        public bool light;
        public bool medium;
        public bool heavy;

        public static bool operator ==(MovementAndButtonInput a, MovementAndButtonInput b)
        {
            return (a.movement == b.movement) && (a.light == b.light) && (a.medium == b.medium) && (a.heavy == b.heavy);
        }
        public static bool operator !=(MovementAndButtonInput a, MovementAndButtonInput b)
        {
            return (a.movement != b.movement) || (a.light != b.light) || (a.medium != b.medium) || (a.heavy != b.heavy);
        }
    }

    public int juggleLimit = 2;
    public int InputBufferSize;
    public int MotionInputBuffer;
    public SimulationState baseState;
    public int speed = 1;
    public int gravity = -20;

    private Dictionary<long, SimulationState> history = new Dictionary<long, SimulationState>();
    private long startFrame = -1;
    private long lastFrame = -1;
    private Character player1Character; 
    private Character player2Character;
    public Dictionary<long, SimulationState> GetHistory()
    {
        return history;
    }
    public void ResetHistory()
    {
        history = new Dictionary<long, SimulationState>();
    }

    public AnimationData GetAnimation(int n, Character character)
    {
        if (n >= 100)
        {
            return character.specialAnimations[n - 100];
        }
        return character.animations[n];
    }

    public SimulationState GetFrameState(long frame)
    {
        SimulationState ret = baseState;
        if (frame <= startFrame)
        {
            return baseState;
        }
        if (!history.TryGetValue(frame, out ret))
            Debug.Log("No such frame exists " + frame.ToString());
        return ret;
    }

    public bool CheckCollision(Rectengale a, Rectengale b)
    {
        return Mathf.Abs(a.posX - b.posX) * 2 < (a.sizeX + b.sizeX) &&
               Mathf.Abs(a.posY - b.posY) * 2 < (a.sizeY + b.sizeY);
    }
    public bool CheckCollision(Rectengale a, Rectengale b, out int centerX, out int centerY)
    {
        centerX = 0;
        centerY = 0;

        if (!CheckCollision(a, b))
            return false;

        int aLeft = a.posX - a.sizeX / 2;
        int aRight = a.posX + a.sizeX / 2;
        int aBottom = a.posY - a.sizeY / 2;
        int aTop = a.posY + a.sizeY / 2;

        int bLeft = b.posX - b.sizeX / 2;
        int bRight = b.posX + b.sizeX / 2;
        int bBottom = b.posY - b.sizeY / 2;
        int bTop = b.posY + b.sizeY / 2;

        int overlapLeft = Mathf.Max(aLeft, bLeft);
        int overlapRight = Mathf.Min(aRight, bRight);

        int overlapBottom = Mathf.Max(aBottom, bBottom);
        int overlapTop = Mathf.Min(aTop, bTop);

        centerX = (overlapLeft + overlapRight) / 2;
        centerY = (overlapBottom + overlapTop) / 2;

        return true;
    }
    private bool isInAir(PlayerChangebleStats player)
    {
        if (player.PlayerPosition.y <= 0)
        {
            return false;
        }
        return true;
    }
    private void PlayAnimation(ref PlayerChangebleStats result, Character character, int anim)
    {
        result.PlayerNextAnimation = GetAnimation(anim, character).nextAnim;
        result.PlayerNextAnimationFrame = 0;
        result.HitLanded = 0;
        if (GetAnimation(anim, character).data.inAir)
        {
            result.PlayerNextAnimationFrame = result.PlayerAnimationFrame + GetAnimation(anim, character).data.frames.Length;
            result.PlayerNextAnimation = result.PlayerAnimation;
        }
        result.PlayerAnimationFrame = 0;
        result.PlayerAnimation = anim;
    }
    private void PlayAnimation(ref PlayerChangebleStats result, Character character, int anim, int frame)
    {
        PlayAnimation(ref result, character, anim);
        result.PlayerAnimationFrame = frame;
        if (GetAnimation(anim, character).data.frames.Length <= frame)
            result.PlayerAnimationFrame = GetAnimation(anim, character).data.frames.Length - 1;
    }
    MovementInput[] SortInputs(int[] arr)
    {
        int prevInput = -1;
        List<MovementInput> movementBuffer = new List<MovementInput>();

        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] == prevInput)
            {
                MovementInput input = movementBuffer[movementBuffer.Count - 1];
                input.holdTime++;
                movementBuffer[movementBuffer.Count - 1] = input;
            }
            else
            {
                MovementInput input = new MovementInput();
                input.input = arr[i];
                input.holdTime = 1;

                movementBuffer.Add(input);
                prevInput = arr[i];
            }
        }

        //for (int i = 0; i < movementBuffer.Count; i++)
        //{
        //    if (movementBuffer[i].holdTime == 64) break;
        //    Debug.Log(
        //        "Input: " + movementBuffer[i].input +
        //        " HoldTime: " + movementBuffer[i].holdTime
        //    );
        //}

        return movementBuffer.ToArray();
    }
    ButtonInput[] SortInputs(bool[] arr, long currentFrame)
    {
        bool prevInput = false;
        List<ButtonInput> movementBuffer = new List<ButtonInput>();

        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] == prevInput && i != 0)
            {
                ButtonInput input = movementBuffer[movementBuffer.Count - 1];
                input.holdTime++;
                movementBuffer[movementBuffer.Count - 1] = input;
            }
            else
            {
                ButtonInput input = new ButtonInput();
                input.buttonDown = arr[i];
                input.holdTime = 1;

                movementBuffer.Add(input);
                prevInput = arr[i];
            }
            if (currentFrame - i > startFrame && startFrame != -1 && i != 0)
            {
                if (GetFrameState(currentFrame - i).skipFrames > 0)
                {
                    ButtonInput input = movementBuffer[movementBuffer.Count - 1];
                    input.holdTime--;
                    movementBuffer[movementBuffer.Count - 1] = input;
                }
            }
        }

        return movementBuffer.ToArray();
    }
    bool CanCancelInto(PlayerChangebleStats result, Character character, int anim)
    {
        AnimBase currentAnim = GetAnimation(result.PlayerAnimation, character).data;
        AnimBase nextAnim = GetAnimation(anim, character).data;
        int hitLanded = Mathf.Min(result.HitLanded, currentAnim.frames[result.PlayerAnimationFrame].cancelLvl.Length - 1);
        if (result.PlayerAnimation != anim &&
            currentAnim.frames[result.PlayerAnimationFrame].cancelLvl[hitLanded] <= nextAnim.cancelLvl &&
            nextAnim.inAir == isInAir(result))
            return true;
        return false;
    }
    private bool PressedButtonInInputBuffer(ButtonInput[] buffer)
    {
        if (buffer[0].buttonDown == true && buffer[0].holdTime < InputBufferSize) return true;
        if (buffer[0].buttonDown == false && buffer.Length >= 2)
        {
            if (buffer[1].buttonDown == true && buffer[0].holdTime + buffer[1].holdTime < InputBufferSize)
            {
                return true;
            }
        }
        return false;
    }

	private Motion GetMotion(MovementInput[] movementInputs) 
	{
		int holdTime = 0; 
		int[,] motions = {
			{6, 2, 3},
			{4, 2, 1},
			{2, 3, 6},
			{2, 1, 4}
		};
		int[] lengths = { 3, 3, 3, 3};
		int[] progress = { 0, 0, 0, 0 }; 
		Motion mostPossible = Motion.None;
		for (int i = 0; i < movementInputs.Length; i++) 
		{
			if (holdTime >= MotionInputBuffer) break;
			holdTime += movementInputs[i].holdTime;
			for (int j = 0; j < motions.GetLength(0); j++)
			{
				if (progress[j] == -1) continue;
				if (movementInputs[i].input == motions[j, lengths[j] - progress[j] - 1]) 
				{
					progress[j]++;
				}
			}
			for (int j = 0; j < motions.GetLength(0); j++) 
			{
				if (progress[j] >= lengths[j]) 
				{
                    switch(j)
					{
					    case 0:
						    mostPossible = Motion.ZMotionForward;
							progress[j] = -1;
							break;
					    case 1:
						    mostPossible = Motion.ZMotionBackward;
							progress[j] = -1;
							break;
					    case 2:
						    mostPossible = Motion.QuarterCircleForward;
							progress[j] = -1;
							break;
					    case 3:
						    mostPossible = Motion.QuarterCircleBackward;
							progress[j] = -1;
							break;
					    default:
						    mostPossible = Motion.None;
							break;
					}
				}
			}
		}
		return mostPossible;
	}

    private PlayerChangebleStats CalculatePerPlayer(MovementAndButtonInput[] inputs, PlayerChangebleStats result, Character character, long currentFrame)
    {
        int movement = inputs[0].movement;
        if (movement > 9 || movement < 1)
        {
            return result;
        }

        int[] movementBufferNotSorted = new int[64];
        bool[] lightButtonBufferNotSorted = new bool[64];
        bool[] mediumButtonBufferNotSorted = new bool[64];
        bool[] heavyButtonBufferNotSorted = new bool[64];

        int direction = 1;

        if (!result.IsLookingRight)
        {
            if (movement % 3 == 1)
            {
                movement += 2;
            }
            else if (movement % 3 == 0)
            {
                movement -= 2;
            }
            direction = -1;
        }
        for (long i = 0; i < 64; i++)
        {
            if (i < inputs.Length)
            {
                MovementAndButtonInput inputPast = inputs[i];
                int m = (int)inputPast.movement;
                if (!result.IsLookingRight)
                {
                    if (m % 3 == 1)
                    {
                        m += 2;
                    }
                    else if (m % 3 == 0)
                    {
                        m -= 2;
                    }
                    direction = -1;
                }
                movementBufferNotSorted[i] = m;
                lightButtonBufferNotSorted[i] = inputPast.light;
                mediumButtonBufferNotSorted[i] = inputPast.medium;
                heavyButtonBufferNotSorted[i] = inputPast.heavy;
            }
            else
            {
                movementBufferNotSorted[i] = 5;
                lightButtonBufferNotSorted[i] = false;
                mediumButtonBufferNotSorted[i] = false;
                heavyButtonBufferNotSorted[i] = false;
            }
        }

        MovementInput[] movementBuffer = SortInputs(movementBufferNotSorted);
        ButtonInput[] lightButtonBuffer = SortInputs(lightButtonBufferNotSorted, currentFrame);
        ButtonInput[] mediumButtonBuffer = SortInputs(mediumButtonBufferNotSorted, currentFrame);
        ButtonInput[] heavyButtonBuffer = SortInputs(heavyButtonBufferNotSorted, currentFrame);

        result.IsInAir = isInAir(result);

        //Stepping over to next frame of animation and changing it based on the inputs

        AnimBase currentAnimation = GetAnimation(result.PlayerAnimation, character).data;

        if (result.PlayerAnimation != Animations.KnockdownRec || result.Health > 0)
            result.PlayerAnimationFrame++;

        if (result.PlayerAnimation == Animations.GetHitUp || result.PlayerAnimation == Animations.GetHitCrouch || result.PlayerAnimation == Animations.GetHitDown || result.PlayerAnimation == Animations.GetHitAir ||
            result.PlayerAnimation == Animations.BlockHigh || result.PlayerAnimation == Animations.BlockLow)
        {
            if (result.PlayerAnimationFrame >= currentAnimation.frames.Length)
            {
                result.PlayerAnimationFrame = currentAnimation.frames.Length - 1;
            }
            result.InHitstun--;
            if (result.InHitstun <= 0)
            {
                result.PlayerAnimation = Animations.Idle;
                result.PlayerAnimationFrame = 0;
                result.InHitstun = 0;
            }
            if (result.PlayerAnimation == Animations.GetHitAir && !isInAir(result))
            {
                result.PlayerAnimation = Animations.KnockdownRec;
                result.PlayerAnimationFrame = 0;
                result.InHitstun = 0;
                result.PlayerPosition.y = 0;
            }
        }

        currentAnimation = GetAnimation(result.PlayerAnimation, character).data;

        if (currentAnimation.inAir && !isInAir(result))
        {
            int jumpAnimLength = GetAnimation(Animations.JumpStraight, character).data.frames.Length;
            PlayAnimation(ref result, character, Animations.JumpStraight, jumpAnimLength - 1);
        }

        currentAnimation = GetAnimation(result.PlayerAnimation, character).data;
        if (currentAnimation.frames.Length <= result.PlayerAnimationFrame)
        {
            PlayAnimation(ref result, character, result.PlayerNextAnimation, result.PlayerNextAnimationFrame);
        }
        if (character.name == "Boxer")
        {
			if (GetMotion(movementBuffer) != Motion.None)
				Debug.Log(GetMotion(movementBuffer));
            int rushAnimationNumber = 106;
			if (GetMotion(movementBuffer) == Motion.QuarterCircleForward)
            {
                if (PressedButtonInInputBuffer(heavyButtonBuffer) && CanCancelInto(result, character, rushAnimationNumber + 2))
                {
                    PlayAnimation(ref result, character, rushAnimationNumber + 2);
                }
                if (PressedButtonInInputBuffer(mediumButtonBuffer) && CanCancelInto(result, character, rushAnimationNumber + 1))
                {
                    PlayAnimation(ref result, character, rushAnimationNumber + 1);
                }
                if (PressedButtonInInputBuffer(lightButtonBuffer) && CanCancelInto(result, character, rushAnimationNumber))
                {
                    PlayAnimation(ref result, character, rushAnimationNumber);
                }
            }
            int[] dpForwrd = { 6, 2, 3 };
            int dpAnimationNumber = 103;
            if (GetMotion(movementBuffer) == Motion.ZMotionForward)
            {
                if (PressedButtonInInputBuffer(heavyButtonBuffer) && CanCancelInto(result, character, dpAnimationNumber + 2))
                {
                    PlayAnimation(ref result, character, dpAnimationNumber + 2);
                }
                if (PressedButtonInInputBuffer(mediumButtonBuffer) && CanCancelInto(result, character, dpAnimationNumber + 1))
                {
                    PlayAnimation(ref result, character, dpAnimationNumber + 1);
                }
                if (PressedButtonInInputBuffer(lightButtonBuffer) && CanCancelInto(result, character, dpAnimationNumber))
                {
                    PlayAnimation(ref result, character, dpAnimationNumber);
                }
            }
        }
        if (PressedButtonInInputBuffer(lightButtonBuffer) && PressedButtonInInputBuffer(mediumButtonBuffer) && CanCancelInto(result, character, Animations.ThrowHit))
        {
            PlayAnimation(ref result, character, Animations.ThrowHit);
        }
        if (PressedButtonInInputBuffer(heavyButtonBuffer))
        {
            if (character.name == "Boxer")
            {
                if (CanCancelInto(result, character, 101) && movement == 6)
                    PlayAnimation(ref result, character, 101);
                else if (CanCancelInto(result, character, 102) && movement == 3)
                    PlayAnimation(ref result, character, 102);
            }
            if (CanCancelInto(result, character, Animations.Heavy) && movement != 1 && movement != 2 && movement != 3)
                PlayAnimation(ref result, character, Animations.Heavy);
            else if (CanCancelInto(result, character, Animations.HeavyCrouch) && (movement == 1 || movement == 2 || movement == 3))
                PlayAnimation(ref result, character, Animations.HeavyCrouch);
            else if (CanCancelInto(result, character, Animations.JumpHeavy))
                PlayAnimation(ref result, character, Animations.JumpHeavy);
        }
        if (PressedButtonInInputBuffer(mediumButtonBuffer))
        {
            if (CanCancelInto(result, character, Animations.Medium) && movement != 1 && movement != 2 && movement != 3)
                PlayAnimation(ref result, character, Animations.Medium);
            else if (CanCancelInto(result, character, Animations.MediumCrouch) && (movement == 1 || movement == 2 || movement == 3))
                PlayAnimation(ref result, character, Animations.MediumCrouch);
            else if (CanCancelInto(result, character, Animations.JumpMedium))
                PlayAnimation(ref result, character, Animations.JumpMedium);
        }
        if (PressedButtonInInputBuffer(lightButtonBuffer))
        {
            if (character.name == "Boxer")
            {
                if (CanCancelInto(result, character, 100) && movement == 4)
                    PlayAnimation(ref result, character, 100);
            }
            if (CanCancelInto(result, character, Animations.Light) && movement != 1 && movement != 2 && movement != 3)
                PlayAnimation(ref result, character, Animations.Light);
            else if (CanCancelInto(result, character, Animations.LightCrouch) && (movement == 1 || movement == 2 || movement == 3))
                PlayAnimation(ref result, character, Animations.LightCrouch);
            else if (CanCancelInto(result, character, Animations.JumpLight))
                PlayAnimation(ref result, character, Animations.JumpLight);
        }
        if (movement == 4)
        {
            if (movementBuffer.Length >= 3 &&
                    movementBuffer[0].holdTime <= 10 &&
                    movementBuffer[1].input == 5 && movementBuffer[1].holdTime <= 10 &&
                    movementBuffer[2].input == 4 && movementBuffer[2].holdTime <= 10 &&
                    CanCancelInto(result, character, Animations.DashBackward))
            {
                PlayAnimation(ref result, character, Animations.DashBackward);
            }
            else if (CanCancelInto(result, character, Animations.WalkBack))
            {

                PlayAnimation(ref result, character, Animations.WalkBack);
            }
        }
        else if (movement == 6)
        {
            if (movementBuffer.Length >= 3 &&
                    movementBuffer[0].holdTime <= 10 &&
                    movementBuffer[1].input == 5 && movementBuffer[1].holdTime <= 10 &&
                    movementBuffer[2].input == 6 && movementBuffer[2].holdTime <= 10 &&
                    CanCancelInto(result, character, Animations.DashForward))
            {
                PlayAnimation(ref result, character, Animations.DashForward);
            }
            else if (CanCancelInto(result, character, Animations.WalkForward))
            {

                PlayAnimation(ref result, character, Animations.WalkForward);
            }
        }
        else if (CanCancelInto(result, character, Animations.Crouch) && (movement == 2 || movement == 3))
        {
            PlayAnimation(ref result, character, Animations.Crouch);
        }
        else if (CanCancelInto(result, character, Animations.CrouchBlock) && movement == 1)
        {
            PlayAnimation(ref result, character, Animations.CrouchBlock);
        }
        else if (CanCancelInto(result, character, Animations.JumpStraight) && movement == 8)
        {
            PlayAnimation(ref result, character, Animations.JumpStraight);
        }
        else if (CanCancelInto(result, character, Animations.JumpForward) && movement == 9)
        {
            PlayAnimation(ref result, character, Animations.JumpForward);
        }
        else if (CanCancelInto(result, character, Animations.JumpBack) && movement == 7)
        {
            PlayAnimation(ref result, character, Animations.JumpBack);
        }
        else if (CanCancelInto(result, character, Animations.Idle) && movement == 5)
        {
            PlayAnimation(ref result, character, Animations.Idle);
        }

        currentAnimation = GetAnimation(result.PlayerAnimation, character).data;

        if (currentAnimation.frames[result.PlayerAnimationFrame].setVelocityHbool)
            result.PlayerVelocity.x = currentAnimation.frames[result.PlayerAnimationFrame].setVelocityHorizontal * direction;
        if (currentAnimation.frames[result.PlayerAnimationFrame].setVelocityVbool)
            result.PlayerVelocity.y = currentAnimation.frames[result.PlayerAnimationFrame].setVelocityVertical;
        if (currentAnimation.frames[result.PlayerAnimationFrame].setAccelerationHbool)
            result.PlayerAcceleration.x = currentAnimation.frames[result.PlayerAnimationFrame].setAccelerationHorizontal * direction;
        if (currentAnimation.frames[result.PlayerAnimationFrame].setAccelerationVbool)
            result.PlayerAcceleration.y = currentAnimation.frames[result.PlayerAnimationFrame].setAccelerationVertical;

        result.PlayerVelocity.x += result.PlayerAcceleration.x;
        result.PlayerVelocity.y += result.PlayerAcceleration.y;

        if (result.PlayerAnimation == Animations.GetHitUp || result.PlayerAnimation == Animations.GetHitCrouch || result.PlayerAnimation == Animations.GetHitDown ||
            result.PlayerAnimation == Animations.BlockHigh || result.PlayerAnimation == Animations.BlockLow)
        {
            if (result.PlayerVelocity.x * direction > 0)
            {
                result.PlayerVelocity.x = 0;
            }
        }

        result.PlayerPosition.x += result.PlayerVelocity.x;
        result.PlayerPosition.y += result.PlayerVelocity.y;
        result.PlayerPosition.x += currentAnimation.frames[result.PlayerAnimationFrame].addPosX * direction;
        result.PlayerPosition.y += currentAnimation.frames[result.PlayerAnimationFrame].addPosY;

        //Making sure that the player doesn't fall of the ground

        if (result.PlayerPosition.y < 0)
        {
            result.PlayerPosition.y = 0;
        }

        return result;
    }
    public void SetStartParams(long frame, Character player1C, Character player2C)
    {
        startFrame = frame;
        player1Character = player1C;
        player2Character = player2C;
        ResetHistory();
    }

    public SimulationState Simulate(MovementAndButtonInput[] player1Inputs, MovementAndButtonInput[] player2Inputs, long currentFrame)
    {
        if (currentFrame < startFrame) return baseState;
        SimulationState state = GetFrameState(currentFrame - 1);
        int skipFrames = state.skipFrames;
        state.player1LandedHit = new Vector2Int(-100000, -100000);
        state.player2LandedHit = new Vector2Int(-100000, -100000);
        if (currentFrame % speed != 0)
        {
            history[currentFrame] = state;
            return state;
        }
        if (skipFrames > 0)
        {
            skipFrames--;
            state.skipFrames = skipFrames;
            history[currentFrame] = state;
            return state;
        }

        int player1MovementInput = player1Inputs[0].movement;
        int player2MovementInput = player2Inputs[0].movement;

        //Calculating the players position based on velocity and acceleration and also playing animations based on players inputs

        PlayerChangebleStats player1Data = CalculatePerPlayer(player1Inputs, state.Player1Data, player1Character, currentFrame);
        PlayerChangebleStats player2Data = CalculatePerPlayer(player2Inputs, state.Player2Data, player2Character, currentFrame);

        //Setting which way the players look

        Frame player1Frame = GetAnimation(player1Data.PlayerAnimation, player1Character).data.frames[player1Data.PlayerAnimationFrame];
        Frame player2Frame = GetAnimation(player2Data.PlayerAnimation, player2Character).data.frames[player2Data.PlayerAnimationFrame];

        if (!isInAir(player1Data) && (player1Frame.cancelLvl[Mathf.Min(player1Data.HitLanded, player1Frame.cancelLvl.Length - 1)] == 0 || player1Frame.canRotate))
        {
            if (player1Data.PlayerPosition.x > player2Data.PlayerPosition.x)
            {
                player1Data.IsLookingRight = false;
            }
            else
            {
                player1Data.IsLookingRight = true;
            }
        }

        if (!isInAir(player2Data) && (player2Frame.cancelLvl[Mathf.Min(player2Data.HitLanded, player2Frame.cancelLvl.Length - 1)] == 0 || player2Frame.canRotate))
        {
            if (player2Data.PlayerPosition.x > player1Data.PlayerPosition.x)
            {
                player2Data.IsLookingRight = false;
            }
            else
            {
                player2Data.IsLookingRight = true;
            }
        }

        int player1Dir = 1;

        if (!player1Data.IsLookingRight)
        {
            if (player1MovementInput % 3 == 1)
            {
                player1MovementInput += 2;
            }
            else if (player1MovementInput % 3 == 0)
            {
                player1MovementInput -= 2;
            }
            player1Dir = -1;
        }

        int player2Dir = 1;

        if (!player2Data.IsLookingRight)
        {
            if (player2MovementInput % 3 == 1)
            {
                player2MovementInput += 2;
            }
            else if (player2MovementInput % 3 == 0)
            {
                player2MovementInput -= 2;
            }
            player2Dir = -1;
        }

        //Collision Box collision check (aka. make sure that the players are far enough from each other)

        Rectengale player1Collision = player1Frame.collisionBox;
        Rectengale player2Collision = player2Frame.collisionBox;
        player1Collision.posX *= player1Dir;
        player2Collision.posX *= player2Dir;
        player1Collision.posX += player1Data.PlayerPosition.x;
        player1Collision.posY += player1Data.PlayerPosition.y;
        player2Collision.posX += player2Data.PlayerPosition.x;
        player2Collision.posY += player2Data.PlayerPosition.y;
        int midle;
        int verticalMidle;
        if (CheckCollision(player1Collision, player2Collision, out midle, out verticalMidle))
        {
            Rectengale player1CollisionCopy = player1Frame.collisionBox;
            Rectengale player2CollisionCopy = player2Frame.collisionBox;
            if (player1Collision.posX == player2Collision.posX)
            {
                SimulationState prevState = GetFrameState(currentFrame - 1);
                Frame player1PrevFrame = GetAnimation(prevState.Player1Data.PlayerAnimation, player1Character).data.frames[prevState.Player1Data.PlayerAnimationFrame];
                Frame player2PrevFrame = GetAnimation(prevState.Player2Data.PlayerAnimation, player2Character).data.frames[prevState.Player2Data.PlayerAnimationFrame];

                int player1prevDir = 1;
                int player2prevDir = 1;
                if (prevState.Player1Data.IsLookingRight) player1prevDir = -1;
                if (prevState.Player2Data.IsLookingRight) player2prevDir = -1;

                int player1CollisonPrevPosX = prevState.Player1Data.PlayerPosition.x + player1Frame.collisionBox.posX * player1prevDir;
                int player2CollisonPrevPosX = prevState.Player2Data.PlayerPosition.x + player2Frame.collisionBox.posX * player2prevDir;

                if (player1CollisonPrevPosX < player2CollisonPrevPosX)
                {
                    player2Collision.posX++;
                    player1Collision.posX--;
                }
                else 
                { 
                    player1Collision.posX++;
                    player2Collision.posX--;
                }
            }
            if (player1Collision.posX < midle)
            {
                player1Data.PlayerPosition.x = midle - player1CollisionCopy.sizeX / 2 - player1CollisionCopy.posX * player1Dir;
            }
            else if (player1Collision.posX > midle)
            {
                player1Data.PlayerPosition.x = midle + player1CollisionCopy.sizeX / 2 - player1CollisionCopy.posX * player1Dir;
            }
            if (player2Collision.posX < midle)
            {
                player2Data.PlayerPosition.x = midle - player2CollisionCopy.sizeX / 2 - player2CollisionCopy.posX * player2Dir;
            }
            else if (player2Collision.posX > midle)
            {
                player2Data.PlayerPosition.x = midle + player2CollisionCopy.sizeX / 2 - player2CollisionCopy.posX * player2Dir;
            }
        }

        //Detecting if anyone landed a hit or a throw

        int player1Gothit = -1;
        int player2Gothit = -1;
        bool player1GotThrown = false;
        bool player2GotThrown = false;
        int player1HitX = 0;
        int player2HitX = 0;
        int player1HitY = 0;
        int player2HitY = 0;

        if (isInAir(player2Data) == player1Frame.isAirThrow && player2Data.InHitstun <= 0)
        {
            for (int i = 0; i < player1Frame.throwhitbox.Length; i++)
            {
                for (int j = 0; j < player2Frame.throwbox.Length; j++)
                {
                    player1Collision = player1Frame.throwhitbox[i];
                    player2Collision = player2Frame.throwbox[j];
                    player1Collision.posX *= player1Dir;
                    player2Collision.posX *= player2Dir;
                    player1Collision.posX += player1Data.PlayerPosition.x;
                    player1Collision.posY += player1Data.PlayerPosition.y;
                    player2Collision.posX += player2Data.PlayerPosition.x;
                    player2Collision.posY += player2Data.PlayerPosition.y;

                    if (CheckCollision(player1Collision, player2Collision))
                    {
                        player2GotThrown = true;
                        break;
                    }
                }
                if (player2GotThrown)
                    break;
            }
        }

        if (isInAir(player2Data) == player2Frame.isAirThrow && player1Data.InHitstun <= 0)
        {
            for (int i = 0; i < player2Frame.throwhitbox.Length; i++)
            {
                for (int j = 0; j < player1Frame.throwbox.Length; j++)
                {
                    player1Collision = player2Frame.throwhitbox[i];
                    player2Collision = player1Frame.throwbox[j];
                    player1Collision.posX *= player1Dir;
                    player2Collision.posX *= player2Dir;
                    player1Collision.posX += player1Data.PlayerPosition.x;
                    player1Collision.posY += player1Data.PlayerPosition.y;
                    player2Collision.posX += player2Data.PlayerPosition.x;
                    player2Collision.posY += player2Data.PlayerPosition.y;

                    if (CheckCollision(player1Collision, player2Collision))
                    {
                        player1GotThrown = true;
                        break;
                    }
                }
                if (player1GotThrown)
                    break;
            }
        }

        if (player1Data.HitLanded < player1Frame.hitboxLand)
        {
            for (int i = 0; i < player1Frame.hitbox.Length; i++)
            {
                for (int j = 0; j < player2Frame.hurtbox.Length; j++)
                {
                    player1Collision = player1Frame.hitbox[i];
                    player2Collision = player2Frame.hurtbox[j];
                    player1Collision.posX *= player1Dir;
                    player2Collision.posX *= player2Dir;
                    player1Collision.posX += player1Data.PlayerPosition.x;
                    player1Collision.posY += player1Data.PlayerPosition.y;
                    player2Collision.posX += player2Data.PlayerPosition.x;
                    player2Collision.posY += player2Data.PlayerPosition.y;

                    if (isInAir(player2Data) && player2Data.juggleScaling > juggleLimit)
                    {
                        break;
                    }

                    if (CheckCollision(player1Collision, player2Collision, out player2HitX, out player2HitY))
                    {
                        int isBlocking = -1;

                        if (player2MovementInput == 4 &&
                            (player2Data.PlayerAnimation == Animations.WalkBack ||
                            player2Data.PlayerAnimation == Animations.BlockHigh ||
                            player2Data.PlayerAnimation == Animations.BlockLow))
                        {
                            player2Collision = player2Character.blockHightBox;
                            isBlocking = Animations.BlockHigh;
                        }
                        else if (player2MovementInput == 1 &&
                            (player2Data.PlayerAnimation == Animations.CrouchBlock ||
                            player2Data.PlayerAnimation == Animations.BlockHigh ||
                            player2Data.PlayerAnimation == Animations.BlockLow))
                        {
                            player2Collision = player2Character.blockLowBox;
                            isBlocking = Animations.BlockLow;
                        }

                        player2Collision.posX *= player2Dir;
                        player2Collision.posX += player2Data.PlayerPosition.x;
                        player2Collision.posY += player2Data.PlayerPosition.y;

                        int didBlock = -1;

                        if (isBlocking != -1 && (CheckCollision(player1Collision, player2Collision) || !player1Frame.canHitHighOrLow))
                        {
                            didBlock = isBlocking;
                        }

                        if (player1Collision.posY > (player2Character.blockHightBox.posY + player2Character.blockLowBox.posY) / 2 && didBlock == -1)
                        {
                            player2Gothit = Animations.GetHitUp;
                        }
                        else if (didBlock == -1)
                        {
                            player2Gothit = Animations.GetHitDown;
                        }
                        else
                        {
                            player2Gothit = didBlock;
                        }
                        if (didBlock == -1 && (isInAir(player2Data) || player1Frame.alwaysLaunch || player2Data.Health - player1Frame.hitboxDamage <= 0))
                        {
                            player2Gothit = Animations.GetHitAir;
                        }
                        if (didBlock == -1 && (player2Data.PlayerAnimation == Animations.Crouch || player2Data.PlayerAnimation == Animations.CrouchBlock))
                        {
                            player2Gothit = Animations.GetHitCrouch;
                        }
                        break;
                    }
                }
                if (player2Gothit != -1)
                    break;
            }
        }

        if (player2Data.HitLanded < player2Frame.hitboxLand)
        {
            for (int i = 0; i < player2Frame.hitbox.Length; i++)
            {
                for (int j = 0; j < player1Frame.hurtbox.Length; j++)
                {
                    player2Collision = player2Frame.hitbox[i];
                    player1Collision = player1Frame.hurtbox[j];
                    player2Collision.posX *= player2Dir;
                    player1Collision.posX *= player1Dir;
                    player2Collision.posX += player2Data.PlayerPosition.x;
                    player2Collision.posY += player2Data.PlayerPosition.y;
                    player1Collision.posX += player1Data.PlayerPosition.x;
                    player1Collision.posY += player1Data.PlayerPosition.y;

                    if (isInAir(player1Data) && player1Data.juggleScaling > juggleLimit)
                    {
                        break;
                    }

                    if (CheckCollision(player2Collision, player1Collision, out player1HitX, out player1HitY))
                    {
                        int isBlocking = -1;

                        if (player1MovementInput == 4 &&
                            (player1Data.PlayerAnimation == Animations.WalkBack ||
                             player1Data.PlayerAnimation == Animations.BlockHigh ||
                             player1Data.PlayerAnimation == Animations.BlockLow))
                        {
                            player1Collision = player1Character.blockHightBox;
                            isBlocking = Animations.BlockHigh;
                        }
                        else if (player1MovementInput == 1 &&
                            (player1Data.PlayerAnimation == Animations.CrouchBlock ||
                             player1Data.PlayerAnimation == Animations.BlockHigh ||
                             player1Data.PlayerAnimation == Animations.BlockLow))
                        {
                            player1Collision = player1Character.blockLowBox;
                            isBlocking = Animations.BlockLow;
                        }

                        player1Collision.posX *= player1Dir;
                        player1Collision.posX += player1Data.PlayerPosition.x;
                        player1Collision.posY += player1Data.PlayerPosition.y;

                        int didBlock = -1;

                        if (isBlocking != -1 && (CheckCollision(player2Collision, player1Collision) || !player2Frame.canHitHighOrLow))
                        {
                            didBlock = isBlocking;
                        }

                        if (player2Collision.posY > (player1Character.blockHightBox.posY + player1Character.blockLowBox.posY) / 2 && didBlock == -1)
                        {
                            player1Gothit = Animations.GetHitUp;
                        }
                        else if (didBlock == -1)
                        {
                            player1Gothit = Animations.GetHitDown;
                        }
                        else
                        {
                            player1Gothit = didBlock;
                        }
                        if (didBlock == -1 && (isInAir(player1Data) || player2Frame.alwaysLaunch || player1Data.Health - player2Frame.hitboxDamage <= 0))
                        {
                            player1Gothit = Animations.GetHitAir;
                        }
                        break;
                    }
                }

                if (player1Gothit != -1)
                    break;
            }
        }
        if (player1Data.InHitstun == 0 && player1Data.PlayerAnimation != Animations.BlockLow && player1Data.PlayerAnimation != Animations.BlockHigh)
        {
            player2Data.Combo = 0;
        }
        if (player2Data.InHitstun == 0 && player2Data.PlayerAnimation != Animations.BlockLow && player2Data.PlayerAnimation != Animations.BlockHigh)
        {
            player1Data.Combo = 0;
        }

        if (!isInAir(player1Data))
        {
            player1Data.juggleScaling = 0;
        }
        if (!isInAir(player2Data))
        {
            player2Data.juggleScaling = 0;
        }

        if (player1GotThrown && player2GotThrown)
        {
            player1GotThrown = false;
            player2GotThrown = false;
        }

        //Apply the required data if pl1 or pl2 got hit or thrown
        if (!player1GotThrown && player2Frame.throwhitbox.Length > 0)
        {
            PlayAnimation(ref player2Data, player2Character, player2Frame.setAnimOnMiss, player2Frame.setAnimFrameOnMiss);
        }

        if (!player2GotThrown && player1Frame.throwhitbox.Length > 0)
        {
            PlayAnimation(ref player1Data, player2Character, player1Frame.setAnimOnMiss, player1Frame.setAnimFrameOnMiss);
        }

        if (player1GotThrown)
        {
            player1Data.IsLookingRight = !player2Data.IsLookingRight;
            player1Data.PlayerPosition = player2Data.PlayerPosition + player2Frame.setOpponentPositionOnThrow * player2Dir;
            PlayAnimation(ref player1Data, player1Character, Animations.InfiniteHitstun);
        }
        if (player2GotThrown)
        {
            player2Data.IsLookingRight = !player1Data.IsLookingRight;
            player2Data.PlayerPosition = player1Data.PlayerPosition + player1Frame.setOpponentPositionOnThrow * player1Dir;
            PlayAnimation(ref player2Data, player2Character, Animations.InfiniteHitstun);
        }

        if (player1Gothit != -1)
        {
            if (player1Gothit == Animations.BlockHigh || player1Gothit == Animations.BlockLow)
            {
                player1Data.InHitstun = player2Frame.hitboxBlockStun;
                player1Data.Health -= player2Frame.chipDamage;
                if (player1Data.Health <= 0) player1Data.Health = 1;
                player1Data.PlayerAnimation = player1Gothit;
                player1Data.PlayerAnimationFrame = 0;
                player1Data.PlayerNextAnimation = Animations.Idle;
                player1Data.PlayerNextAnimationFrame = 0;
                if ((player1Data.PlayerPosition.x <= -9990 && player2Dir == -1) || (player1Data.PlayerPosition.x >= 9990 && player2Dir == 1))
                {
                    if (!isInAir(player2Data))
                    {
                        player2Data.PlayerVelocity.x = -player2Frame.hitboxPushOnBlock * player2Dir;
                        player2Data.PlayerAcceleration.x = player2Data.PlayerVelocity.x / -12;
                    }
                }
                else
                {
                    player1Data.PlayerVelocity.x = player2Frame.hitboxPushOnBlock * player2Dir;
                    player1Data.PlayerAcceleration.x = player1Data.PlayerVelocity.x / -12;
                }
                player2Data.HitLanded = player2Frame.hitboxLand;
                skipFrames = player2Frame.hitStopOnBlock;
            }
            else
            {
                state.player2LandedHit = new Vector2Int(player1HitX, player1HitY);
                player2Data.Combo++;
                player1Data.InHitstun = player2Frame.hitboxHitStun;
                player1Data.Health -= player2Frame.hitboxDamage;
                if (player1Gothit == Animations.GetHitAir)
                {
                    player1Data.InHitstun = 999999;
                    player1Data.PlayerPosition.y++;
                    player1Data.PlayerAcceleration.y = gravity;
                }
                if (player1Gothit == Animations.GetHitAir && player2Data.Combo != 0) player1Data.juggleScaling += player2Frame.addJuggleScaling;
                player1Data.PlayerAnimation = player1Gothit;
                player1Data.PlayerAnimationFrame = 0;
                player1Data.PlayerNextAnimation = Animations.Idle;
                player1Data.PlayerNextAnimationFrame = 0;
                if ((player1Data.PlayerPosition.x <= -9990 && player2Dir == -1) || (player1Data.PlayerPosition.x >= 9990 && player2Dir == 1))
                {
                    if (!isInAir(player2Data))
                    {
                        player2Data.PlayerVelocity.x = -player2Frame.hitboxPush * player2Dir;
                        player2Data.PlayerAcceleration.x = player2Data.PlayerVelocity.x / -12;
                    }
                }
                else
                {
                    player1Data.PlayerVelocity.x = player2Frame.hitboxPush * player2Dir;
                    player1Data.PlayerAcceleration.x = player1Data.PlayerVelocity.x / -12;
                    if (player1Gothit == Animations.GetHitAir)
                    {
                        player1Data.PlayerVelocity.x = player2Frame.hitboxPushAirHorizontal * player2Dir;
                        player1Data.PlayerAcceleration.x = 0;
                    }
                }
                if (player1Gothit == Animations.GetHitAir) player1Data.PlayerVelocity.y = player2Frame.hitboxPushAirVertical;
                if (player1Gothit == Animations.GetHitAir && player1Data.Health <= 0) player1Data.PlayerVelocity.y = 350;
                player2Data.HitLanded = player2Frame.hitboxLand;
                skipFrames = player2Frame.hitStop;
                if (player1Data.Health <= 0) skipFrames = 20;
            }
        }

        if (player2Gothit != -1)
        {
            if (player2Gothit == Animations.BlockHigh || player2Gothit == Animations.BlockLow)
            {
                player2Data.InHitstun = player1Frame.hitboxBlockStun;
                player2Data.Health -= player1Frame.chipDamage;
                if (player2Data.Health <= 0) player2Data.Health = 1;
                player2Data.PlayerAnimation = player2Gothit;
                player2Data.PlayerAnimationFrame = 0;
                player2Data.PlayerNextAnimation = Animations.Idle;
                player2Data.PlayerNextAnimationFrame = 0;
                if ((player2Data.PlayerPosition.x <= -9990 && player1Dir == -1) || (player2Data.PlayerPosition.x >= 9990 && player1Dir == 1))
                {

                    if (!isInAir(player1Data))
                    {
                        player1Data.PlayerVelocity.x = -player1Frame.hitboxPushOnBlock * player1Dir;
                        player1Data.PlayerAcceleration.x = player1Data.PlayerVelocity.x / -12;
                    }
                }
                else
                {
                    player2Data.PlayerVelocity.x = player1Frame.hitboxPushOnBlock * player1Dir;
                    player2Data.PlayerAcceleration.x = player2Data.PlayerVelocity.x / -12;
                }
                player1Data.HitLanded = player1Frame.hitboxLand;
                if (skipFrames < player1Frame.hitStopOnBlock)
                    skipFrames = player1Frame.hitStopOnBlock;
            }
            else
            {
                state.player1LandedHit = new Vector2Int(player2HitX, player2HitY);
                player1Data.Combo++;
                player2Data.InHitstun = player1Frame.hitboxHitStun;
                player2Data.Health -= player1Frame.hitboxDamage;
                if (player2Gothit == Animations.GetHitAir)
                { 
                    player2Data.InHitstun = 999999;
                    player2Data.PlayerPosition.y++;
                    player2Data.PlayerAcceleration.y = gravity;
                }
                if (player2Gothit == Animations.GetHitAir && player1Data.Combo != 0) player2Data.juggleScaling += player1Frame.addJuggleScaling;
                player2Data.PlayerAnimation = player2Gothit;
                player2Data.PlayerAnimationFrame = 0;
                player2Data.PlayerNextAnimation = Animations.Idle;
                player2Data.PlayerNextAnimationFrame = 0;
                if ((player2Data.PlayerPosition.x <= -9990 && player1Dir == -1) || (player2Data.PlayerPosition.x >= 9990 && player1Dir == 1))
                {
                    if (!isInAir(player1Data))
                    {
                        player1Data.PlayerVelocity.x = -player1Frame.hitboxPush * player1Dir;
                        player1Data.PlayerAcceleration.x = player1Data.PlayerVelocity.x / -12;
                    }
                }
                else
                {
                    player2Data.PlayerVelocity.x = player1Frame.hitboxPush * player1Dir;
                    player2Data.PlayerAcceleration.x = player2Data.PlayerVelocity.x / -12;
                    if (player2Gothit == Animations.GetHitAir)
                    {
                        player2Data.PlayerVelocity.x = player1Frame.hitboxPushAirHorizontal * player1Dir;
                        player2Data.PlayerAcceleration.x = 0;
                    }
                }
                if (player2Gothit == Animations.GetHitAir) player2Data.PlayerVelocity.y = player1Frame.hitboxPushAirVertical;
                if (player2Gothit == Animations.GetHitAir && player2Data.Health <= 0) player2Data.PlayerVelocity.y = 350;
                player1Data.HitLanded = player1Frame.hitboxLand;
                if (skipFrames < player1Frame.hitStop)
                    skipFrames = player1Frame.hitStop;
                if (player2Data.Health <= 0) skipFrames = 20;
            }
        }

        //Making sure that the players are not out of bounds

        if (player1Data.PlayerPosition.x < -10000)
        {
            player1Data.PlayerPosition.x = -10000;
        }
        if (player1Data.PlayerPosition.x > 10000)
        {
            player1Data.PlayerPosition.x = 10000;
        }

        if (player2Data.PlayerPosition.x < -10000)
        {
            player2Data.PlayerPosition.x = -10000;
        }
        if (player2Data.PlayerPosition.x > 10000)
        {
            player2Data.PlayerPosition.x = 10000;
        }
        state.Player1Data = player1Data;
        state.Player2Data = player2Data;
        state.skipFrames = skipFrames;
        history[currentFrame] = state;
        if (lastFrame < currentFrame)
        {
            lastFrame = currentFrame;
        }
        return state;
    }

    private void OnDrawGizmos()
    {
        if (player1Character == null || player2Character == null) return;
        float x = 0.5f;
        SimulationState state = GetFrameState(lastFrame);
        Frame player1Frame = GetAnimation(state.Player1Data.PlayerAnimation, player1Character).data.frames[state.Player1Data.PlayerAnimationFrame];
        Frame player2Frame = GetAnimation(state.Player2Data.PlayerAnimation, player2Character).data.frames[state.Player2Data.PlayerAnimationFrame];
        Vector3 player1Pos = new Vector3(state.Player1Data.PlayerPosition.x / 1000.0f, state.Player1Data.PlayerPosition.y / 1000.0f + x, -1);
        Vector3 player2Pos = new Vector3(state.Player2Data.PlayerPosition.x / 1000.0f, state.Player2Data.PlayerPosition.y / 1000.0f + x, -1);
        int player1Dir = 1;
        int player2Dir = 1;
        if (!state.Player1Data.IsLookingRight)
        {
            player1Dir = -1;
        }
        if (!state.Player2Data.IsLookingRight)
        {
            player2Dir = -1;
        }
        Vector3 boxPos, boxSize;

        Gizmos.color = new Color(0.0f, 0.0f, 1.0f, 0.5f);
        for (int i = 0; i < player1Frame.hurtbox.Length; i++)
        {
            boxPos = new Vector3(player1Frame.hurtbox[i].posX / 1000.0f * player1Dir, player1Frame.hurtbox[i].posY / 1000.0f);
            boxSize = new Vector3(player1Frame.hurtbox[i].sizeX / 1000.0f, player1Frame.hurtbox[i].sizeY / 1000.0f);
            Gizmos.DrawCube(player1Pos + boxPos, boxSize);
        }
        for (int i = 0; i < player2Frame.hurtbox.Length; i++)
        {
            boxPos = new Vector3(player2Frame.hurtbox[i].posX / 1000.0f * player2Dir, player2Frame.hurtbox[i].posY / 1000.0f);
            boxSize = new Vector3(player2Frame.hurtbox[i].sizeX / 1000.0f, player2Frame.hurtbox[i].sizeY / 1000.0f);
            Gizmos.DrawCube(player2Pos + boxPos, boxSize);
        }

        Gizmos.color = new Color(1.0f, 0.0f, 0.0f, 0.5f);
        for (int i = 0; i < player1Frame.hitbox.Length; i++)
        {
            boxPos = new Vector3(player1Frame.hitbox[i].posX / 1000.0f * player1Dir, player1Frame.hitbox[i].posY / 1000.0f);
            boxSize = new Vector3(player1Frame.hitbox[i].sizeX / 1000.0f, player1Frame.hitbox[i].sizeY / 1000.0f);
            Gizmos.DrawCube(player1Pos + boxPos, boxSize);
        }
        for (int i = 0; i < player2Frame.hitbox.Length; i++)
        {
            boxPos = new Vector3(player2Frame.hitbox[i].posX / 1000.0f * player2Dir, player2Frame.hitbox[i].posY / 1000.0f);
            boxSize = new Vector3(player2Frame.hitbox[i].sizeX / 1000.0f, player2Frame.hitbox[i].sizeY / 1000.0f);
            Gizmos.DrawCube(player2Pos + boxPos, boxSize);
        }

        Gizmos.color = new Color(1.0f, 1.0f, 0.0f, 0.5f);
        for (int i = 0; i < player1Frame.throwhitbox.Length; i++)
        {
            boxPos = new Vector3(player1Frame.throwhitbox[i].posX / 1000.0f * player1Dir, player1Frame.throwhitbox[i].posY / 1000.0f);
            boxSize = new Vector3(player1Frame.throwhitbox[i].sizeX / 1000.0f, player1Frame.throwhitbox[i].sizeY / 1000.0f);
            Gizmos.DrawCube(player1Pos + boxPos, boxSize);
        }
        for (int i = 0; i < player2Frame.throwhitbox.Length; i++)
        {
            boxPos = new Vector3(player2Frame.throwhitbox[i].posX / 1000.0f * player2Dir, player2Frame.throwhitbox[i].posY / 1000.0f);
            boxSize = new Vector3(player2Frame.throwhitbox[i].sizeX / 1000.0f, player2Frame.throwhitbox[i].sizeY / 1000.0f);
            Gizmos.DrawCube(player2Pos + boxPos, boxSize);
        }

        Gizmos.color = new Color(1.0f, 0.0f, 1.0f, 0.5f);
        for (int i = 0; i < player1Frame.throwbox.Length; i++)
        {
            boxPos = new Vector3(player1Frame.throwbox[i].posX / 1000.0f * player1Dir, player1Frame.throwbox[i].posY / 1000.0f);
            boxSize = new Vector3(player1Frame.throwbox[i].sizeX / 1000.0f, player1Frame.throwbox[i].sizeY / 1000.0f);
            Gizmos.DrawCube(player1Pos + boxPos, boxSize);
        }
        for (int i = 0; i < player2Frame.throwbox.Length; i++)
        {
            boxPos = new Vector3(player2Frame.throwbox[i].posX / 1000.0f * player2Dir, player2Frame.throwbox[i].posY / 1000.0f);
            boxSize = new Vector3(player2Frame.throwbox[i].sizeX / 1000.0f, player2Frame.throwbox[i].sizeY / 1000.0f);
            Gizmos.DrawCube(player2Pos + boxPos, boxSize);
        }

        Gizmos.color = new Color(0.0f, 1.0f, 0.0f, 0.5f);
        boxPos = new Vector3(player1Frame.collisionBox.posX / 1000.0f * player1Dir, player1Frame.collisionBox.posY / 1000.0f);
        boxSize = new Vector3(player1Frame.collisionBox.sizeX / 1000.0f, player1Frame.collisionBox.sizeY / 1000.0f);
        Gizmos.DrawCube(player1Pos + boxPos, boxSize);
        boxPos = new Vector3(player2Frame.collisionBox.posX / 1000.0f * player2Dir, player2Frame.collisionBox.posY / 1000.0f);
        boxSize = new Vector3(player2Frame.collisionBox.sizeX / 1000.0f, player2Frame.collisionBox.sizeY / 1000.0f);
        Gizmos.DrawCube(player2Pos + boxPos, boxSize);

        Gizmos.color = new Color(0.0f, 1.0f, 1.0f, 0.5f);
        if (state.Player1Data.PlayerAnimation == Animations.WalkBack || state.Player1Data.PlayerAnimation == Animations.BlockHigh)
        {
            boxPos = new Vector3(player1Character.blockHightBox.posX / 1000.0f * player1Dir, player1Character.blockHightBox.posY / 1000.0f);
            boxSize = new Vector3(player1Character.blockHightBox.sizeX / 1000.0f, player1Character.blockHightBox.sizeY / 1000.0f);
            Gizmos.DrawCube(player1Pos + boxPos, boxSize);
        }
        if (state.Player1Data.PlayerAnimation == Animations.CrouchBlock || state.Player1Data.PlayerAnimation == Animations.BlockLow)
        {
            boxPos = new Vector3(player1Character.blockLowBox.posX / 1000.0f * player1Dir, player1Character.blockLowBox.posY / 1000.0f);
            boxSize = new Vector3(player1Character.blockLowBox.sizeX / 1000.0f, player1Character.blockLowBox.sizeY / 1000.0f);
            Gizmos.DrawCube(player1Pos + boxPos, boxSize);
        }
        if (state.Player2Data.PlayerAnimation == Animations.WalkBack || state.Player2Data.PlayerAnimation == Animations.BlockHigh)
        {
            boxPos = new Vector3(player2Character.blockHightBox.posX / 1000.0f * player2Dir, player2Character.blockHightBox.posY / 1000.0f);
            boxSize = new Vector3(player2Character.blockHightBox.sizeX / 1000.0f, player2Character.blockHightBox.sizeY / 1000.0f);
            Gizmos.DrawCube(player2Pos + boxPos, boxSize);
        }
        if (state.Player2Data.PlayerAnimation == Animations.CrouchBlock || state.Player2Data.PlayerAnimation == Animations.BlockLow)
        {
            boxPos = new Vector3(player2Character.blockLowBox.posX / 1000.0f * player2Dir, player2Character.blockLowBox.posY / 1000.0f);
            boxSize = new Vector3(player2Character.blockLowBox.sizeX / 1000.0f, player2Character.blockLowBox.sizeY / 1000.0f);
            Gizmos.DrawCube(player2Pos + boxPos, boxSize);
        }
    }
}
