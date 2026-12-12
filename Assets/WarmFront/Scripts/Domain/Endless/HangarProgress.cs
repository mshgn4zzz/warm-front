using System;

namespace WarmFront.Domain.Endless
{
    public class HangarProgress
    {
        public const int LiveryCount = 5;

        private const int DefaultLiveryMask = 1;
        private const int ValidLiveryMask = (1 << LiveryCount) - 1;
        private const int FirstUpgradePrice = 30;
        private const int UpgradePricePerLevel = 25;
        private const int FirstLiveryPrice = 35;
        private const int LiveryPriceStep = 12;

        public HangarProgress(int coins = 0, float bestDistance = 0f, int glideLevel = 0, int controlLevel = 0,
            int wingLevel = 0, int liveryMask = DefaultLiveryMask, int selectedLivery = 0,
            FlightJournalData journal = null)
        {
            Journal = new FlightJournal(journal);
            Coins = Math.Max(0, coins);
            if (float.IsFinite(bestDistance) && bestDistance > 0f)
            {
                BestDistance = bestDistance;
            }

            Tuning = new GlideTuning(glideLevel, controlLevel, wingLevel);
            LiveryMask = (Math.Max(0, liveryMask) & ValidLiveryMask) | DefaultLiveryMask;
            if (OwnsLivery(selectedLivery))
            {
                SelectedLivery = selectedLivery;
            }
        }

        public FlightJournal Journal { get; }
        public int Coins { get; private set; }
        public float BestDistance { get; private set; }
        public int LiveryMask { get; private set; }
        public int SelectedLivery { get; private set; }
        public GlideTuning Tuning { get; private set; }

        public int GetUpgradeLevel(HangarUpgrade upgrade)
        {
            switch (upgrade)
            {
                case HangarUpgrade.Glide:
                    return Tuning.GlideLevel;

                case HangarUpgrade.Control:
                    return Tuning.ControlLevel;

                case HangarUpgrade.Wing:
                    return Tuning.WingLevel;

                default:
                    return 0;
            }
        }

        public int GetUpgradePrice(HangarUpgrade upgrade)
        {
            int level = GetUpgradeLevel(upgrade);
            if (upgrade < HangarUpgrade.Glide || upgrade > HangarUpgrade.Wing || level >= GlideTuning.MaximumLevel)
            {
                return 0;
            }

            int basePrice = FirstUpgradePrice + (int)upgrade * 5;
            return basePrice + level * UpgradePricePerLevel;
        }

        public bool TryBuyUpgrade(HangarUpgrade upgrade)
        {
            int price = GetUpgradePrice(upgrade);
            if (price == 0 || TrySpendCoins(price) == false)
            {
                return false;
            }

            int glide = Tuning.GlideLevel;
            int control = Tuning.ControlLevel;
            int wing = Tuning.WingLevel;
            switch (upgrade)
            {
                case HangarUpgrade.Glide:
                    glide++;
                    break;

                case HangarUpgrade.Control:
                    control++;
                    break;

                case HangarUpgrade.Wing:
                    wing++;
                    break;
            }

            Tuning = new GlideTuning(glide, control, wing);
            return true;
        }

        public int GetLiveryPrice(int livery)
        {
            if (livery < 1 || livery >= LiveryCount)
            {
                return 0;
            }

            return FirstLiveryPrice + (livery - 1) * LiveryPriceStep;
        }

        public bool OwnsLivery(int livery)
        {
            return livery >= 0 && livery < LiveryCount && (LiveryMask & (1 << livery)) != 0;
        }

        public bool TryBuyLivery(int livery)
        {
            int price = GetLiveryPrice(livery);
            if (price == 0 || OwnsLivery(livery) || TrySpendCoins(price) == false)
            {
                return false;
            }

            LiveryMask |= 1 << livery;
            SelectedLivery = livery;
            return true;
        }

        public bool TrySelectLivery(int livery)
        {
            if (OwnsLivery(livery) == false || SelectedLivery == livery)
            {
                return false;
            }

            SelectedLivery = livery;
            return true;
        }

        public bool TrySpendCoins(int cost)
        {
            if (cost < 0 || Coins < cost)
            {
                return false;
            }

            Coins -= cost;
            return true;
        }

        public void CompleteRun(int earnedCoins, float distance)
        {
            Coins = (int)Math.Min(int.MaxValue, (long)Coins + Math.Max(0, earnedCoins));
            if (float.IsFinite(distance) && distance > BestDistance)
            {
                BestDistance = distance;
            }
        }
    }
}
