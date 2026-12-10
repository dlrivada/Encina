```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.41GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.68 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 590.96 ns |   6.712 ns | 4.439 ns |  0.99 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  60.40 ns |   0.259 ns | 0.154 ns |  0.10 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 595.11 ns |   5.303 ns | 3.156 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |            |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 593.14 ns | 100.556 ns | 5.512 ns |  1.00 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  59.59 ns |   0.968 ns | 0.053 ns |  0.10 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 595.81 ns |  13.229 ns | 0.725 ns |  1.00 |         - |          NA |
