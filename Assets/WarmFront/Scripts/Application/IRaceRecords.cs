namespace WarmFront.Application
{
    public interface IRaceRecords
    {
        public float Read(string courseId);
        public void Save(string courseId, float seconds);
    }
}
