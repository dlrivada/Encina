```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.68 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 589.17 ns |   6.911 ns | 4.571 ns |  0.99 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  59.83 ns |   0.205 ns | 0.122 ns |  0.10 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 592.68 ns |   5.666 ns | 3.747 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |            |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 596.00 ns |  33.505 ns | 1.837 ns |  0.97 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  59.37 ns |   2.352 ns | 0.129 ns |  0.10 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 617.55 ns | 122.604 ns | 6.720 ns |  1.00 |         - |          NA |
