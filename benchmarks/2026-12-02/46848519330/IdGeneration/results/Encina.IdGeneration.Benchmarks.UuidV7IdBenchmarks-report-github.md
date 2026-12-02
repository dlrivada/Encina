```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.81 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error    | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|---------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 431.09 ns | 1.884 ns | 1.246 ns |  1.00 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  48.29 ns | 0.160 ns | 0.106 ns |  0.11 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 433.18 ns | 0.806 ns | 0.479 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |          |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 432.83 ns | 3.461 ns | 0.190 ns |  1.01 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  48.83 ns | 0.339 ns | 0.019 ns |  0.11 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 426.67 ns | 3.848 ns | 0.211 ns |  1.00 |         - |          NA |
