```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.66 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 426.80 ns |  1.471 ns | 0.973 ns |  1.00 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  50.14 ns |  0.174 ns | 0.115 ns |  0.12 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 427.04 ns |  0.877 ns | 0.459 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |           |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 427.10 ns |  5.331 ns | 0.292 ns |  1.01 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  49.65 ns |  0.926 ns | 0.051 ns |  0.12 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 424.55 ns | 35.829 ns | 1.964 ns |  1.00 |         - |          NA |
