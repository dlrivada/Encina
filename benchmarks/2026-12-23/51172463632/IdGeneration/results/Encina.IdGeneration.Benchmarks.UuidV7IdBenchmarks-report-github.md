```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 786.76 ns |  9.712 ns | 5.779 ns |  0.99 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  67.71 ns |  0.329 ns | 0.218 ns |  0.09 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 793.20 ns |  3.355 ns | 1.997 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |           |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 785.93 ns | 90.374 ns | 4.954 ns |  0.98 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  68.38 ns |  0.835 ns | 0.046 ns |  0.09 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 802.02 ns | 61.963 ns | 3.396 ns |  1.00 |         - |          NA |
