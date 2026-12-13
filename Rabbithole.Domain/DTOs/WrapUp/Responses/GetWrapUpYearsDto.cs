namespace Rabbithole.Domain.DTOs.WrapUp.Responses
{
    public class GetWrapUpYearsDto
    {
        /// <summary>The years with listens, newest first</summary>
        public WrapUpYearItem[] Years { get; set; } = [];

        /// <summary>True while the user's earlier listens are still to be copied from ListenBrainz</summary>
        public required bool ImportingListenBrainz { get; set; }
    }

    public class WrapUpYearItem
    {
        public required int Year { get; set; }
        public required int ListenCount { get; set; }
    }
}
