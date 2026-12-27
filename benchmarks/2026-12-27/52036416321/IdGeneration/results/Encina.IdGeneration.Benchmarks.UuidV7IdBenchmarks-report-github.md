```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method             | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |------------ |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 3           | 862.6 ns | 19.76 ns | 11.76 ns |  0.94 |    0.01 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     | 3           | 102.3 ns |  0.90 ns |  0.54 ns |  0.11 |    0.00 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 3           | 919.7 ns |  9.71 ns |  5.78 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |             |          |          |          |       |         |           |             |
| Generate_GetValue  | MediumRun  | 15             | 2           | 10          | 875.1 ns | 17.41 ns | 26.05 ns |  1.03 |    0.04 |         - |          NA |
| NewGuid_Comparison | MediumRun  | 15             | 2           | 10          | 106.6 ns |  0.41 ns |  0.62 ns |  0.13 |    0.00 |         - |          NA |
| Generate           | MediumRun  | 15             | 2           | 10          | 852.2 ns | 17.67 ns | 26.44 ns |  1.00 |    0.00 |         - |          NA |
