```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.65 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 789.58 ns |   6.104 ns | 4.038 ns |  0.95 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  67.55 ns |   0.538 ns | 0.320 ns |  0.08 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 827.83 ns |   3.653 ns | 2.416 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |            |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 829.89 ns | 179.778 ns | 9.854 ns |  1.05 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  67.58 ns |   3.427 ns | 0.188 ns |  0.09 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 793.76 ns |  35.021 ns | 1.920 ns |  1.00 |         - |          NA |
