```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.90GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 603.02 ns |  4.584 ns | 3.032 ns |  0.99 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  61.91 ns |  0.300 ns | 0.178 ns |  0.10 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 608.60 ns |  4.278 ns | 2.830 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |           |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 612.82 ns | 50.258 ns | 2.755 ns |  1.02 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  60.86 ns |  3.249 ns | 0.178 ns |  0.10 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 602.30 ns | 22.976 ns | 1.259 ns |  1.00 |         - |          NA |
