```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.95 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 788.83 ns |   8.699 ns | 5.754 ns |  1.05 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  67.55 ns |   0.081 ns | 0.042 ns |  0.09 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 748.11 ns |   6.952 ns | 4.598 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |            |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 747.14 ns | 167.315 ns | 9.171 ns |  0.99 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  68.79 ns |   9.760 ns | 0.535 ns |  0.09 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 752.42 ns |   3.694 ns | 0.203 ns |  1.00 |         - |          NA |
