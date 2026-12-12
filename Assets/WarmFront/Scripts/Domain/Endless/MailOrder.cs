namespace WarmFront.Domain.Endless
{
    public readonly struct MailOrder
    {
        public const int BaseFare = 20;
        public const int Postage = 6;
        public const float ExpressSeconds = 22f;

        public MailOrder(CourierKind courier, ParcelKind parcel)
        {
            Courier = courier;
            Parcel = parcel;
        }

        public CourierKind Courier { get; }
        public ParcelKind Parcel { get; }

        public static MailOrder Create(int seed, int leg, int origin, int destination, int streak)
        {
            uint mix = unchecked((uint)seed + (uint)leg * 2654435761u);
            mix = unchecked((mix ^ mix >> 16) * 2246822519u);
            uint roll = (mix ^ mix >> 13) % 100u;
            CourierKind recipient = SelectCourier(origin, destination, (int)(mix % 5));
            ParcelKind parcel = SelectParcel(roll, streak);
            return new MailOrder(recipient, parcel);
        }

        public static int ReadRate(int count)
        {
            if (count >= 5)
            {
                return 200;
            }

            if (count >= 3)
            {
                return 150;
            }

            if (count == 2)
            {
                return 125;
            }

            return 100;
        }

        public bool IsBasketOnly()
        {
            return Courier == CourierKind.Balloon || Courier == CourierKind.Airship;
        }

        public int ReadFare(bool isExpress, int count)
        {
            int fare = Postage;
            if (isExpress)
            {
                fare = ReadCourierFare();
            }

            switch (Parcel)
            {
                case ParcelKind.Golden:
                    fare *= 3;
                    break;

                case ParcelKind.Urgent when isExpress:
                    fare *= 2;
                    break;

                case ParcelKind.Fragile:
                    fare += 12;
                    break;

                case ParcelKind.Registered when isExpress:
                    fare += 16;
                    break;
            }

            return (fare * ReadRate(count) + 50) / 100;
        }

        private static CourierKind SelectCourier(int origin, int destination, int variant)
        {
            const int Ocean = 2;
            if (destination == Ocean)
            {
                return CourierKind.Floatplane;
            }

            if (variant == 4 && origin != 1)
            {
                return CourierKind.Biplane;
            }

            switch (origin)
            {
                case 0:
                    return CourierKind.Helicopter;

                case 2:
                case 5:
                    return CourierKind.Floatplane;

                case 3:
                    return CourierKind.Airship;

                case 4:
                    return CourierKind.Balloon;

                case 6:
                    if (variant < 2)
                    {
                        return CourierKind.Airship;
                    }

                    return CourierKind.Balloon;

                case 7:
                    return CourierKind.Racer;

                default:
                    return CourierKind.Biplane;
            }
        }

        private static ParcelKind SelectParcel(uint roll, int streak)
        {
            if (roll < 4 || (streak + 1) % 10 == 0)
            {
                return ParcelKind.Golden;
            }

            if (roll < 19)
            {
                return ParcelKind.Urgent;
            }

            if (roll < 33)
            {
                return ParcelKind.Fragile;
            }

            if (roll < 49)
            {
                return ParcelKind.Registered;
            }

            return ParcelKind.Standard;
        }

        private int ReadCourierFare()
        {
            switch (Courier)
            {
                case CourierKind.Floatplane:
                    return 24;

                case CourierKind.Airship:
                    return 22;

                case CourierKind.Helicopter:
                    return 26;

                case CourierKind.Racer:
                    return 38;

                case CourierKind.Balloon:
                    return 18;

                default:
                    return BaseFare;
            }
        }
    }
}
