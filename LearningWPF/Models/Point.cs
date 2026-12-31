using System;

namespace LearningWPF.Models
{
    public readonly record struct Point(int X, int Y)
    {
        public readonly int X = X; 
        public readonly int Y = Y;

        public static Point operator + (Point a, Point b)=>
            new(a.X + b.X, a.Y + b.Y);
    }
}

