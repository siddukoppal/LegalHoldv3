using System;
using System.Threading;

namespace LH.Data
{
    public abstract class SQLServiceBase : ISQLServiceBase
    {
        private const int maxAttempts = 3;

        protected readonly LHContext context;

        public SQLServiceBase(LHContext context)
        {
            this.context = context;
        }

        public virtual void SaveAllData()
        {               
            this.SaveData();
        }

        private void SaveData(int attempt=0)
        {
            try
            {
                attempt++;
                this.context.SaveChanges();
            }
            catch (Exception ex)
            {
                if (attempt <= maxAttempts)
                {
                    int sleepTimeSeconds = (int)Math.Pow(2, attempt);
                    Thread.Sleep(sleepTimeSeconds * 1000);
                    SaveData(attempt);
                }
                else
                {
                    throw ex;
                }
            }
        }
    }
}
