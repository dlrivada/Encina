```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 770.38 ns |  7.561 ns | 5.001 ns |  0.96 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  67.47 ns |  0.161 ns | 0.084 ns |  0.08 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 805.69 ns |  4.582 ns | 2.727 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |           |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 769.73 ns | 24.345 ns | 1.334 ns |  0.99 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  70.63 ns |  2.227 ns | 0.122 ns |  0.09 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 774.61 ns | 19.260 ns | 1.056 ns |  1.00 |         - |          NA |
