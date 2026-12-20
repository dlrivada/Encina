```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method             | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |------------ |----------:|---------:|---------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 3           | 514.56 ns | 9.700 ns | 5.772 ns |  0.98 |    0.01 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     | 3           |  62.20 ns | 0.197 ns | 0.130 ns |  0.12 |    0.00 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 3           | 522.90 ns | 8.856 ns | 4.632 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |             |           |          |          |       |         |           |             |
| Generate_GetValue  | MediumRun  | 15             | 2           | 10          | 526.67 ns | 4.581 ns | 6.857 ns |  1.00 |    0.02 |         - |          NA |
| NewGuid_Comparison | MediumRun  | 15             | 2           | 10          |  62.29 ns | 0.116 ns | 0.162 ns |  0.12 |    0.00 |         - |          NA |
| Generate           | MediumRun  | 15             | 2           | 10          | 524.57 ns | 5.359 ns | 7.856 ns |  1.00 |    0.00 |         - |          NA |
