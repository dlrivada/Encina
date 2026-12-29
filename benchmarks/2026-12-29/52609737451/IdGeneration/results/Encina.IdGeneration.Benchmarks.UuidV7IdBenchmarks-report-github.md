```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 388.65 ns |   0.791 ns |  0.523 ns |  1.00 |    0.00 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  48.64 ns |   5.341 ns |  3.533 ns |  0.13 |    0.01 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 387.30 ns |   0.971 ns |  0.578 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |           |            |           |       |         |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 391.45 ns | 191.204 ns | 10.481 ns |  1.01 |    0.02 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  44.98 ns |   0.777 ns |  0.043 ns |  0.12 |    0.00 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 386.31 ns |  15.784 ns |  0.865 ns |  1.00 |    0.00 |         - |          NA |
