namespace JExporter
{
    public static class DatabaseSettings
    {
        public const string FrmServer = "109.156.31.172";
        public const string FrmDatabase = "WEBDB";
        public const string FrmUserId = "sdsadmin";
        public const string FrmPassword = "1qaz3edc4rfv%";

        public const string ModelingDbPath = @"X:\SDS\555. Common\Modeling\modeling2.sds";

        public static string FrmConnectionString =>
            string.Format(
                " Data Source={0};" +
                "Initial Catalog={1};" +
                "Persist Security Info=false;Integrated Security=false;User ID={2};" +
                "Password={3};" +
                "enlist=true;Connect Timeout=2;" +
                "MultiSubnetFailover=True;Pooling=False;",
                FrmServer, FrmDatabase, FrmUserId, FrmPassword);
    }
}
