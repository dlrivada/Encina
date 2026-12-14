```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.57 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error    | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|---------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 425.62 ns | 1.076 ns | 0.641 ns |  1.00 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  48.51 ns | 0.249 ns | 0.148 ns |  0.11 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 427.41 ns | 2.348 ns | 1.553 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |          |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 425.46 ns | 7.722 ns | 0.423 ns |  0.99 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  48.65 ns | 0.366 ns | 0.020 ns |  0.11 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 428.21 ns | 6.196 ns | 0.340 ns |  1.00 |         - |          NA |
