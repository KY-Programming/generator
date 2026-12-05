using System;
using System.Collections.Generic;
using KY.Generator;
using Microsoft.AspNetCore.Mvc;
using AspDotNetAnnotations.Models;

namespace AspDotNetAnnotations.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [GenerateAngularService("ClientApp/src/app/date/services", "ClientApp/src/app/date/models")]
    public class DateController : ControllerBase
    {
        [HttpGet("[action]")]
        public DateTime Get()
        {
            return DateTime.Now;
        }

        [HttpGet("[action]")]
        public DateTime[] GetArray()
        {
            return new[] { DateTime.Now, DateTime.Now.AddHours(-1), DateTime.Now.AddHours(-2) };
        }

        [HttpGet("[action]")]
        public List<DateTime> GetList()
        {
            return new List<DateTime>(this.GetArray());
        }

        [HttpGet("[action]")]
        public IEnumerable<DateTime> GetEnumerable()
        {
            return this.GetArray();
        }

        [HttpGet("[action]")]
        public DateModel GetComplex()
        {
            return new DateModel();
        }

        [HttpGet("[action]")]
        public DateModel[] GetComplexArray()
        {
            return new[] { new DateModel(), new DateModel() };
        }

        [HttpGet("[action]")]
        public List<DateModel> GetComplexList()
        {
            return new List<DateModel>(this.GetComplexArray());
        }

        [HttpGet("[action]")]
        public IEnumerable<DateModel> GetComplexEnumerable()
        {
            return this.GetComplexArray();
        }

        [HttpGet("[action]")]
        public DateArrayWrapper GetWrappedArray()
        {
            return new DateArrayWrapper();
        }

        [HttpGet("[action]")]
        public DateModelWrapper GetWrappedModel()
        {
            return new DateModelWrapper();
        }

        [HttpGet("[action]")]
        public IEnumerable<DateModelWrapper> GetWrappedModelList()
        {
            yield return new DateModelWrapper();
        }

        [HttpGet("[action]")]
        public DateModelWrapperListWrapper GetWrappedModelListWrapper()
        {
            return new DateModelWrapperListWrapper();
        }

        [HttpGet("[action]")]
        public IEnumerable<DateModelWrapperListWrapper> GetWrappedModelListWrapperList()
        {
            yield return new DateModelWrapperListWrapper();
        }

        [HttpGet("[action]")]
        public DateModelWrapperWithDate GetWrappedModelWithDate()
        {
            return new DateModelWrapperWithDate();
        }

        [HttpGet("[action]")]
        public DateModelArrayWrapper GetWrappedModelArray()
        {
            return new DateModelArrayWrapper();
        }

        [HttpGet("[action]")]
        public GenericResult<DateModel> GetGenericWithModel()
        {
            return new GenericResult<DateModel>(new List<DateModel> { new DateModel() });
        }

        [HttpPost("[action]")]
        public void Post(DateTime date)
        { }

        [HttpGet("[action]")]
        public DateOnly GetDateOnly()
        {
            return DateOnly.FromDateTime(DateTime.Now);
        }

        [HttpGet("[action]")]
        public TimeOnly GetTimeOnly()
        {
            return TimeOnly.FromDateTime(DateTime.Now);
        }

        [HttpGet("[action]")]
        public DateOnly? GetNullableDateOnly()
        {
            return null;
        }

        [HttpGet("[action]")]
        public List<DateOnly> GetDateOnlyList()
        {
            return new List<DateOnly> { this.GetDateOnly() };
        }

        [HttpGet("[action]/{date}")]
        public DateOnly GetNextDay(DateOnly date)
        {
            return date.AddDays(1);
        }

        [HttpGet("[action]")]
        public TimeOnly GetLater(TimeOnly time)
        {
            return time.AddHours(1);
        }

        [HttpGet("[action]")]
        public TemporalModel GetTemporal()
        {
            return new TemporalModel();
        }

        [HttpGet("[action]")]
        public List<TemporalModel> GetTemporalList()
        {
            return new List<TemporalModel> { new TemporalModel() };
        }

        [HttpPost("[action]")]
        public TemporalModel PostTemporal(TemporalModel model)
        {
            return model;
        }

        [HttpGet("[action]")]
        [GenerateMethod(Type = typeof(string))]
        public DateOnly GetDateOnlyAsString()
        {
            return this.GetDateOnly();
        }
    }
}
