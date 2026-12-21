```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.2 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 541.02 ns |  16.550 ns |  9.848 ns |  0.95 |    0.02 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  67.30 ns |   0.840 ns |  0.440 ns |  0.12 |    0.00 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 569.74 ns |  16.355 ns | 10.818 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |           |            |           |       |         |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 547.49 ns | 155.787 ns |  8.539 ns |  0.98 |    0.02 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  66.69 ns |   3.083 ns |  0.169 ns |  0.12 |    0.00 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 560.19 ns | 149.020 ns |  8.168 ns |  1.00 |    0.00 |         - |          NA |
