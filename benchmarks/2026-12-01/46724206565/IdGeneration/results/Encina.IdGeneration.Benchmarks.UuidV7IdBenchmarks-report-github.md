```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.36GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.06 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 511.03 ns |  25.936 ns | 17.155 ns |  0.95 |    0.04 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  63.66 ns |   0.603 ns |  0.359 ns |  0.12 |    0.00 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 537.79 ns |  18.513 ns | 12.245 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |           |            |           |       |         |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 501.48 ns | 161.809 ns |  8.869 ns |  0.97 |    0.03 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  65.70 ns |   4.834 ns |  0.265 ns |  0.13 |    0.00 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 520.05 ns | 365.810 ns | 20.051 ns |  1.00 |    0.00 |         - |          NA |
