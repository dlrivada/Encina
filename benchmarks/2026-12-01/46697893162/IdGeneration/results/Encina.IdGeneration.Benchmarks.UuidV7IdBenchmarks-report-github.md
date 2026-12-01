```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.11 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 510.65 ns |  12.742 ns | 8.428 ns |  0.94 |    0.02 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  65.76 ns |   0.616 ns | 0.408 ns |  0.12 |    0.00 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 545.06 ns |  14.794 ns | 9.786 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |           |            |          |       |         |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 512.78 ns | 109.722 ns | 6.014 ns |  1.03 |    0.01 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  65.92 ns |  16.524 ns | 0.906 ns |  0.13 |    0.00 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 499.52 ns |  34.698 ns | 1.902 ns |  1.00 |    0.00 |         - |          NA |
