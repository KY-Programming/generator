using System;
using System.Collections.Generic;
using KY.Generator;

namespace AspDotNetAnnotations.Models
{
    public class DateModel
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime Date { get; set; } = DateTime.Now;
    }

    public class DateModelWrapper
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateModel Model { get; set; } = new DateModel();
    }

    public class DateModelWrapperWithDate
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime Date { get; set; } = DateTime.Now;
        public DateModel Model { get; set; } = new DateModel();
    }

    public class DateModelArrayWrapper
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateModel[] Models { get; set; } = { new DateModel(), new DateModel()};
    }

    public class DateArrayWrapper
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime[] Dates { get; set; } = { DateTime.Now, DateTime.Now.AddHours(-1) };
    }

    public class DateModelWrapperListWrapper
    {
        public List<DateModelWrapper> List { get; set; } = new List<DateModelWrapper> { new DateModelWrapper() };
    }

    public class TemporalModel
    {
        public DateOnly Day { get; set; } = DateOnly.FromDateTime(DateTime.Now);
        public TimeOnly Time { get; set; } = TimeOnly.FromDateTime(DateTime.Now);
        public DateOnly? OptionalDay { get; set; }
        public List<DateOnly> Days { get; set; } = new List<DateOnly>();
        public DateTime Moment { get; set; } = DateTime.Now;
        public DateModel Model { get; set; } = new DateModel();

        [GenerateProperty(Type = typeof(string))]
        public DateOnly DayAsString { get; set; }
    }
}