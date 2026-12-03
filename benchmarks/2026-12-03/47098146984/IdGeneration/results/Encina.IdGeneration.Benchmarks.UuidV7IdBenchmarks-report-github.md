```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.81 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error    | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|---------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 429.91 ns | 0.940 ns | 0.622 ns |  1.00 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  49.36 ns | 0.119 ns | 0.071 ns |  0.12 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 428.78 ns | 1.578 ns | 1.044 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |          |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 432.21 ns | 5.462 ns | 0.299 ns |  1.01 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  48.99 ns | 1.523 ns | 0.083 ns |  0.11 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 426.89 ns | 3.927 ns | 0.215 ns |  1.00 |         - |          NA |
