using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Models;

[Table("LoaiBaiViet")]
public partial class LoaiBaiViet
{
    [Key]
    public int Id { get; set; }

    [StringLength(100)]
    public string TenLoai { get; set; } = null!;

    [InverseProperty("IdLoaiBaiVietNavigation")]
    public virtual ICollection<BaiViet> BaiViets { get; set; } = new List<BaiViet>();
}
