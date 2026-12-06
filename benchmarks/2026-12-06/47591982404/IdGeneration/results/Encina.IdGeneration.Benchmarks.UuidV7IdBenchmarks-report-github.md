```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.1 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method             | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 3           | 755.12 ns |  6.226 ns |  4.118 ns | 754.63 ns |  0.94 |    0.01 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     | 3           |  68.80 ns |  0.323 ns |  0.214 ns |  68.85 ns |  0.09 |    0.00 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 3           | 799.43 ns |  4.775 ns |  3.158 ns | 800.10 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |             |           |           |           |           |       |         |           |             |
| Generate_GetValue  | MediumRun  | 15             | 2           | 10          | 749.03 ns |  2.415 ns |  3.463 ns | 749.21 ns |  0.98 |    0.02 |         - |          NA |
| NewGuid_Comparison | MediumRun  | 15             | 2           | 10          |  68.40 ns |  0.045 ns |  0.058 ns |  68.39 ns |  0.09 |    0.00 |         - |          NA |
| Generate           | MediumRun  | 15             | 2           | 10          | 768.15 ns | 13.009 ns | 18.656 ns | 780.15 ns |  1.00 |    0.00 |         - |          NA |
