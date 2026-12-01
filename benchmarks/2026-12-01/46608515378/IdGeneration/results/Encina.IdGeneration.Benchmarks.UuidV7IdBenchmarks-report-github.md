```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.08 GB Available
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 557.5 ns |  16.04 ns |  9.55 ns |  1.00 |    0.02 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     | 465.4 ns |  11.01 ns |  7.28 ns |  0.84 |    0.02 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 556.3 ns |  10.56 ns |  6.98 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |          |           |          |       |         |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 555.1 ns | 203.67 ns | 11.16 ns |  1.03 |    0.03 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           | 476.5 ns | 202.59 ns | 11.10 ns |  0.89 |    0.02 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 536.7 ns | 210.35 ns | 11.53 ns |  1.00 |    0.00 |         - |          NA |
