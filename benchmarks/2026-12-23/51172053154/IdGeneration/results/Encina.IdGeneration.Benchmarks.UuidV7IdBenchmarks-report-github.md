```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.2 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 548.90 ns |  12.215 ns |  7.269 ns |  0.99 |    0.02 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  63.83 ns |   0.735 ns |  0.486 ns |  0.12 |    0.00 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 554.63 ns |  10.117 ns |  6.692 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |           |            |           |       |         |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 542.84 ns | 255.150 ns | 13.986 ns |  1.01 |    0.03 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  63.51 ns |  13.565 ns |  0.744 ns |  0.12 |    0.00 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 537.03 ns | 135.350 ns |  7.419 ns |  1.00 |    0.00 |         - |          NA |
