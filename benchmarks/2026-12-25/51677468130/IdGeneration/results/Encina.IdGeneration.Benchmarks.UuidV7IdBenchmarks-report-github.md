```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method             | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error    | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |------------ |----------:|---------:|----------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 3           | 657.06 ns | 2.716 ns |  1.421 ns |  0.98 |    0.01 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     | 3           |  54.99 ns | 0.147 ns |  0.097 ns |  0.08 |    0.00 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 3           | 672.10 ns | 7.361 ns |  4.869 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |             |           |          |           |       |         |           |             |
| Generate_GetValue  | MediumRun  | 15             | 2           | 10          | 678.74 ns | 8.822 ns | 12.368 ns |  1.01 |    0.02 |         - |          NA |
| NewGuid_Comparison | MediumRun  | 15             | 2           | 10          |  51.55 ns | 0.177 ns |  0.265 ns |  0.08 |    0.00 |         - |          NA |
| Generate           | MediumRun  | 15             | 2           | 10          | 671.27 ns | 4.668 ns |  6.695 ns |  1.00 |    0.00 |         - |          NA |
