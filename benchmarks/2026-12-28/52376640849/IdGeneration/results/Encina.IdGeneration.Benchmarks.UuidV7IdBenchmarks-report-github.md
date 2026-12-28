```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 660.04 ns |  2.731 ns | 1.806 ns |  0.97 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  51.76 ns |  0.402 ns | 0.239 ns |  0.08 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 680.92 ns |  8.278 ns | 5.475 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |           |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 699.82 ns | 14.060 ns | 0.771 ns |  1.04 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  51.51 ns | 10.547 ns | 0.578 ns |  0.08 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 670.23 ns | 50.150 ns | 2.749 ns |  1.00 |         - |          NA |
