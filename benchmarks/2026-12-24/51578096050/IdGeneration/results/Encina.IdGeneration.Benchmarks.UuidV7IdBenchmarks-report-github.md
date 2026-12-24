```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 424.51 ns |  1.212 ns | 0.802 ns |  1.00 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  49.26 ns |  0.114 ns | 0.068 ns |  0.12 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 424.63 ns |  1.664 ns | 1.101 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |           |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 427.25 ns | 15.190 ns | 0.833 ns |  1.00 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  48.45 ns |  0.421 ns | 0.023 ns |  0.11 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 425.48 ns |  6.082 ns | 0.333 ns |  1.00 |         - |          NA |
