using System;
using System.Collections.Generic;

namespace TorreDeGambiarra
{
    public sealed class TowerRules
    {
        public const int FirstMilestone = 1200;
        public const int PointsPerPiece = 25;
        public const int StartingLives = 4;
        public const int Fridge = 2;
        public const int Plank = 3;
        public const float DropClearance = 0.26f;
        public const float StableFor = 1.5f;
        private static readonly int[] AllPieces = { 0, 1, 2, 3, 4, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19 };

        private readonly Random random;
        private readonly List<int> bag = new List<int>();
        private bool openingPiece = true;
        private float stillTime;
        private bool lostThisTurn;

        public TowerRules(int seed)
        {
            random = new Random(seed);
            Current = 0;
            Next = 1;
            for (int index = 2; index < AllPieces.Length; index++)
                bag.Add(AllPieces[index]);
        }

        public int Current { get; private set; }
        public int Next { get; private set; }
        public int Reserved { get; private set; } = -1;
        public int ReservesLeft { get; private set; } = 3;
        public int Lives { get; private set; } = StartingLives;
        public int Turns { get; private set; }
        public bool FridgeDone { get; private set; }
        public bool PlankDone { get; private set; }
        public int ActiveChallenge => Turns >= 2 && (Current == Fridge && !FridgeDone || Current == Plank && !PlankDone)
            ? Current : -1;
        public bool EarnedChallenge { get; private set; }
        public int Best { get; private set; }
        public long BestScore { get; private set; }
        public int ScoringHeight { get; private set; }
        public int ScoringPieces { get; private set; }
        public int Last { get; private set; }
        public bool Settling { get; private set; }
        public bool Ended => Lives == 0 || Won;
        public bool Won { get; private set; }
        public bool CanFinish => !Settling && !Ended && Best >= FirstMilestone;
        public float StableFraction => Math.Min(1f, stillTime / StableFor);
        public bool CanReserve => !Settling && !Ended && ReservesLeft > 0;

        public bool UseReserve()
        {
            if (!CanReserve)
                return false;

            int previous = Current;
            if (Reserved < 0)
                AdvancePiece();
            else
                Current = Reserved;
            Reserved = previous;
            ReservesLeft--;
            return true;
        }

        public void Drop()
        {
            if (Settling || Ended)
                return;
            Settling = true;
            EarnedChallenge = false;
            stillTime = 0;
            lostThisTurn = false;
        }

        public bool FinishRun()
        {
            if (!CanFinish)
                return false;
            Won = true;
            return true;
        }

        public bool Evaluate(float delta, bool settled, bool fell, float height, bool qualifies = false, int stablePieces = 0)
        {
            if (!Settling || Ended)
                return false;
            lostThisTurn |= fell;
            stillTime = settled && !fell ? stillTime + delta : 0;
            if (stillTime < StableFor)
                return false;

            Settling = false;
            if (lostThisTurn)
                Lives--;
            Last = (int)Math.Max(0, Math.Min(int.MaxValue, Math.Round(height * 100d)));
            if (!lostThisTurn)
            {
                if (Best < FirstMilestone && Last >= FirstMilestone)
                    Lives = Math.Min(StartingLives, Lives + 1);
                Best = Math.Max(Best, Last);
                long score = Last + (long)PointsPerPiece * stablePieces;
                if (score > BestScore || score == BestScore && Last > ScoringHeight)
                {
                    BestScore = score;
                    ScoringHeight = Last;
                    ScoringPieces = stablePieces;
                }
                if (qualifies && ActiveChallenge >= 0)
                {
                    FridgeDone |= Current == Fridge;
                    PlankDone |= Current == Plank;
                    ReservesLeft = Math.Min(3, ReservesLeft + 1);
                    EarnedChallenge = true;
                }
            }
            Turns++;
            if (!Ended)
                AdvancePiece();
            return true;
        }

        private void AdvancePiece()
        {
            Current = Next;
            Next = DrawPiece();
        }

        private int DrawPiece()
        {
            if (bag.Count == 0)
                bag.AddRange(AllPieces);
            int slot = openingPiece ? bag.IndexOf(random.Next(16, 18)) : random.Next(bag.Count);
            openingPiece = false;
            int piece = bag[slot];
            bag.RemoveAt(slot);
            return piece;
        }
    }
}
