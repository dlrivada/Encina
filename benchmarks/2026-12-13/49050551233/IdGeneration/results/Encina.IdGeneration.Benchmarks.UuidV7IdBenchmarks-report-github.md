```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.74 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method             | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 3           | 642.44 ns |  4.520 ns |  2.690 ns |  0.99 |    0.01 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     | 3           |  51.60 ns |  0.255 ns |  0.152 ns |  0.08 |    0.00 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 3           | 649.12 ns |  4.442 ns |  2.323 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |             |           |           |           |       |         |           |             |
| Generate_GetValue  | MediumRun  | 15             | 2           | 10          | 648.79 ns |  1.540 ns |  2.208 ns |  0.94 |    0.04 |         - |          NA |
| NewGuid_Comparison | MediumRun  | 15             | 2           | 10          |  51.59 ns |  0.091 ns |  0.131 ns |  0.07 |    0.00 |         - |          NA |
| Generate           | MediumRun  | 15             | 2           | 10          | 690.91 ns | 23.125 ns | 33.165 ns |  1.00 |    0.00 |         - |          NA |
