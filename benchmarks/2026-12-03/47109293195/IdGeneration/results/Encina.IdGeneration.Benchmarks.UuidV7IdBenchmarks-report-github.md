```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 816.66 ns |  13.696 ns | 9.059 ns |  1.06 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  68.77 ns |   0.248 ns | 0.164 ns |  0.09 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 770.60 ns |   7.567 ns | 5.005 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |            |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 802.41 ns |  20.228 ns | 1.109 ns |  1.04 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  67.47 ns |   1.632 ns | 0.089 ns |  0.09 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 773.77 ns | 100.803 ns | 5.525 ns |  1.00 |         - |          NA |
