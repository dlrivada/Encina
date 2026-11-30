```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.02 GB Available
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 767.3 ns |   5.30 ns |  3.51 ns |  1.01 |    0.00 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     | 674.2 ns |   3.26 ns |  2.15 ns |  0.89 |    0.00 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 757.2 ns |   2.75 ns |  1.64 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |          |           |          |       |         |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 824.3 ns | 511.05 ns | 28.01 ns |  1.06 |    0.03 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           | 673.1 ns |  37.09 ns |  2.03 ns |  0.87 |    0.00 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 778.1 ns |  81.02 ns |  4.44 ns |  1.00 |    0.00 |         - |          NA |
