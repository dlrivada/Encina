```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 547.55 ns | 16.175 ns | 10.699 ns |  0.99 |    0.02 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  65.74 ns |  1.220 ns |  0.638 ns |  0.12 |    0.00 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 551.01 ns | 10.739 ns |  7.103 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |           |           |           |       |         |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 545.97 ns | 70.893 ns |  3.886 ns |  0.96 |    0.01 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  68.91 ns | 32.513 ns |  1.782 ns |  0.12 |    0.00 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 567.41 ns | 36.468 ns |  1.999 ns |  1.00 |    0.00 |         - |          NA |
