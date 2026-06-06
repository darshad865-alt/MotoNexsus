using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MotoNexus.Models
{
    public class ForumPost
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;
        public DateTime PostedAt { get; set; }
        public int Likes { get; set; } = 0;
        public string UserId { get; set; } = string.Empty;

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }

        // These references work because the classes are defined below in the same namespace
        public virtual List<PostMedia> MediaAttachments { get; set; } = new List<PostMedia>();
        public virtual List<ForumComment> Comments { get; set; } = new List<ForumComment>();
    }

    public class PostMedia
    {
        [Key]
        public int Id { get; set; }
        public string Url { get; set; } = string.Empty;
        public MediaType Type { get; set; }
        public int PostId { get; set; }

        [ForeignKey("PostId")]
        public virtual ForumPost? Post { get; set; }
    }

    public class ForumComment
    {
        [Key]
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public DateTime PostedAt { get; set; }
        public int PostId { get; set; }

        [ForeignKey("PostId")]
        public virtual ForumPost? Post { get; set; }
        public string UserId { get; set; } = string.Empty;

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }

        // --- ADD THESE FOR REPLIES ---
        public int? ParentCommentId { get; set; }

        [ForeignKey("ParentCommentId")]
        public virtual ForumComment? ParentComment { get; set; }
        public virtual List<ForumComment> Replies { get; set; } = new List<ForumComment>();
    }

    public enum MediaType { TextOnly, Image, Video, Audio }
}