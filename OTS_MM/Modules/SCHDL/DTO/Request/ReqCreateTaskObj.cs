using System;
using System.ComponentModel.DataAnnotations;

namespace Modules.SCHEDULE.Dtos
{
    public class ReqCreateTaskObj
    {
        [Required]
        public string OrderNo { get; set; } = default!;

        [Required]
        public int DelayInMinutes { get; set; }
    }
}