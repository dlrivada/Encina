```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.11 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 648.81 ns |   2.643 ns | 1.748 ns |  0.95 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  51.49 ns |   0.216 ns | 0.113 ns |  0.08 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 680.81 ns |   3.734 ns | 2.222 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |            |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 661.91 ns | 155.985 ns | 8.550 ns |  1.02 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  51.60 ns |   1.570 ns | 0.086 ns |  0.08 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 649.73 ns |  14.487 ns | 0.794 ns |  1.00 |         - |          NA |
