```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.63 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 700.96 ns |   9.798 ns |  6.481 ns |  1.02 |    0.01 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  51.38 ns |   0.309 ns |  0.184 ns |  0.07 |    0.00 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 690.01 ns |   5.490 ns |  3.267 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |           |            |           |       |         |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 655.73 ns |  45.349 ns |  2.486 ns |  0.99 |    0.02 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  51.45 ns |   1.432 ns |  0.078 ns |  0.08 |    0.00 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 660.20 ns | 291.745 ns | 15.992 ns |  1.00 |    0.00 |         - |          NA |
