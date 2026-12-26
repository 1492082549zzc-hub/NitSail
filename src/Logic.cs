using System;
namespace LumaDock {
    public static class Logic {
        public static int Clamp(int x,int lo,int hi) { return Math.Min(hi,Math.Max(lo,x)); }
        public static int Raw(int percent) { return 400+596*Clamp(percent,0,100); }
        public static int Percent(int raw) { return Clamp((int)Math.Round((raw-400)/596.0),0,100); }
        public static int Curve(double lux,int lo,int hi) {
            double[] x={0,20,80,200,500,1000};
            int[] y={8,12,24,42,63,80};
            int i=1;
            while(i<x.Length-1 && lux>x[i]) i++;
            double f=(lux-x[i-1])/(x[i]-x[i-1]);
            return Clamp((int)Math.Round(y[i-1]+Math.Min(1,Math.Max(0,f))*(y[i]-y[i-1])),lo,hi);
        }
        public static int Target(int goal,int n,int lo,int hi) {
            return Math.Abs(n-goal)>=3 || goal<lo || goal>hi ? Clamp(n,lo,hi) : goal;
        }
        public static int Next(int current,int goal) { return current+Clamp(goal-current,-1,1); }
    }
}
