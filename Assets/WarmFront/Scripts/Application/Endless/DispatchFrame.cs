using System;
using WarmFront.Domain.Endless;

namespace WarmFront.Application.Endless
{
    public readonly struct DispatchFrame
    {
        private readonly MailOrder _order;

        public DispatchFrame(PostalFlight flight, int remaining, DispatchSignal signal)
        {
            _order = flight.Chase.Order;
            Signal = signal;
            IsDaily = flight.Route.IsDaily;
            Day = flight.Route.Day;
            Remaining = remaining;
            Express = flight.Express;
            Delivered = flight.Delivered;
            Destination = flight.Destination;
            Streak = flight.Streak;
            Countdown = 0;
            if (_order.Parcel == ParcelKind.Urgent && flight.Chase.IsActive)
            {
                Countdown = Math.Max(0, (int)Math.Ceiling(MailOrder.ExpressSeconds - flight.Chase.Age));
            }

            Offer = _order.ReadFare(flight.Chase.IsActive, flight.Streak + 1);
            RouteBest = flight.RouteBest;
            Reward = flight.LastReward;
            IsCarrying = flight.IsCarrying;
            IsTraceReward = flight.IsTraceReward;
            IsBasket = _order.IsBasketOnly();
            Postmark = (int)_order.Parcel;
        }

        public DispatchSignal Signal { get; }
        public bool IsDaily { get; }
        public int Day { get; }
        public int Remaining { get; }
        public int Express { get; }
        public int Delivered { get; }
        public int Destination { get; }
        public int Streak { get; }
        public int Countdown { get; }
        public int Offer { get; }
        public int RouteBest { get; }
        public int Reward { get; }
        public bool IsCarrying { get; }
        public bool IsTraceReward { get; }
        public bool IsBasket { get; }
        public int Postmark { get; }

        public string ReadParcel()
        {
            switch (_order.Parcel)
            {
                case ParcelKind.Urgent:
                    return "Срочное";

                case ParcelKind.Fragile:
                    return "Хрупкое";

                case ParcelKind.Registered:
                    return "Заказное";

                case ParcelKind.Golden:
                    return "Золотое";

                default:
                    return "Письмо";
            }
        }

        public string ReadMark()
        {
            switch (_order.Parcel)
            {
                case ParcelKind.Urgent:
                    return "СРОЧНО ×2";

                case ParcelKind.Fragile:
                    return "ХРУПКОЕ";

                case ParcelKind.Registered:
                    return "ЗАКАЗНОЕ";

                case ParcelKind.Golden:
                    return "ЗОЛОТО ×3";

                default:
                    return "НА БОРТУ";
            }
        }

        public string ReadRecipient()
        {
            switch (_order.Courier)
            {
                case CourierKind.Floatplane:
                    return "К гидроплану";

                case CourierKind.Helicopter:
                    return "К вертолёту";

                case CourierKind.Airship:
                    return "К дирижаблю";

                case CourierKind.Balloon:
                    return "К аэростату";

                case CourierKind.Racer:
                    return "Разгонись!";

                default:
                    return "Догони биплан";
            }
        }

        public string ReadPickupHint()
        {
            if (_order.Parcel == ParcelKind.Fragile)
            {
                return "Облетай чаек";
            }

            if (_order.Parcel == ParcelKind.Registered)
            {
                return "Адресату +16";
            }

            return "Письмо взято";
        }

        public string ReadMultiplier()
        {
            switch (MailOrder.ReadRate(Streak))
            {
                case 125:
                    return "×1,25";

                case 150:
                    return "×1,5";

                case 200:
                    return "×2";

                default:
                    return "";
            }
        }
    }
}
