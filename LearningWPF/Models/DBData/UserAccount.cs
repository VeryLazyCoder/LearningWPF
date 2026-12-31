namespace LearningWPF.Models.DBData
{
    public class UserAccount
    {
        public UserAccount(int id, string nickName, int level)
        {
            ID = id;
            NickName = nickName;
            Level = level;
        }

        public int ID { get; }
        public string NickName { get; }
        public int Level { get; private set; }

        public void UpdateLevel(int newLevel)
        {
            if (newLevel >= 1)
                Level = newLevel;
        }

        public override string ToString()
        {
            return $"{NickName} уровня {Level}";
        }

        public void Register()
        {
            CurrentUser.Account = this;
        }
    }
}
