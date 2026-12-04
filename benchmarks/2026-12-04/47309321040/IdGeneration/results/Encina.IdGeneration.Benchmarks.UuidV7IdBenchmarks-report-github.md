```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.04 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 780.92 ns |   5.397 ns | 3.212 ns |  1.04 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  67.39 ns |   0.343 ns | 0.227 ns |  0.09 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 753.74 ns |   5.001 ns | 3.308 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |            |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 750.02 ns |  51.525 ns | 2.824 ns |  0.99 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  72.19 ns |   9.996 ns | 0.548 ns |  0.10 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 758.07 ns | 109.784 ns | 6.018 ns |  1.00 |         - |          NA |
