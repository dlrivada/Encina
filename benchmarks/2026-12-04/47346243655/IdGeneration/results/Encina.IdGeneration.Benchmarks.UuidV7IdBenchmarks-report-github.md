```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.09 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 651.89 ns |  3.634 ns | 2.404 ns |  0.95 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  51.56 ns |  0.198 ns | 0.131 ns |  0.08 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 683.65 ns |  6.990 ns | 4.160 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |           |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 662.37 ns | 80.192 ns | 4.396 ns |  1.01 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  51.43 ns |  0.329 ns | 0.018 ns |  0.08 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 653.05 ns |  9.801 ns | 0.537 ns |  1.00 |         - |          NA |
