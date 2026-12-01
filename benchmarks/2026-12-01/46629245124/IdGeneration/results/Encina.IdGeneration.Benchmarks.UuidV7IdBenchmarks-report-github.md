```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.06 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 491.14 ns |  10.989 ns |  7.269 ns |  0.96 |    0.02 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  63.42 ns |   1.111 ns |  0.735 ns |  0.12 |    0.00 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 511.27 ns |   9.172 ns |  5.458 ns |  1.00 |    0.00 |         - |          NA |
|                    |            |                |             |           |            |           |       |         |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 513.42 ns |  57.725 ns |  3.164 ns |  1.05 |    0.02 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  63.34 ns |  13.605 ns |  0.746 ns |  0.13 |    0.00 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 491.20 ns | 212.751 ns | 11.662 ns |  1.00 |    0.00 |         - |          NA |
