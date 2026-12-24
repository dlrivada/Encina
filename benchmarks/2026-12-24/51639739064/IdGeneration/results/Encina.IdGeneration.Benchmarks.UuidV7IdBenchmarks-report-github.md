```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 675.29 ns |  22.491 ns | 14.877 ns |  0.97 |    0.02 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  51.62 ns |   0.256 ns |  0.152 ns |  0.07 |    0.00 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 696.85 ns |   4.751 ns |  3.143 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |           |            |           |       |         |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 666.13 ns |  44.904 ns |  2.461 ns |  0.98 |    0.01 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  51.30 ns |   1.781 ns |  0.098 ns |  0.08 |    0.00 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 678.26 ns | 126.982 ns |  6.960 ns |  1.00 |    0.00 |         - |          NA |
