```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.54GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.7 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 584.63 ns |  15.674 ns | 10.367 ns |  0.96 |    0.02 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  77.75 ns |   0.346 ns |  0.181 ns |  0.13 |    0.00 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 607.43 ns |  11.376 ns |  6.770 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |           |            |           |       |         |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 617.08 ns | 102.569 ns |  5.622 ns |  0.99 |    0.01 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  76.99 ns |   7.529 ns |  0.413 ns |  0.12 |    0.00 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 622.54 ns | 110.362 ns |  6.049 ns |  1.00 |    0.00 |         - |          NA |
