```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.90GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.91 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 424.09 ns |  1.391 ns | 0.828 ns |  0.97 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  48.59 ns |  0.192 ns | 0.127 ns |  0.11 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 435.02 ns |  1.074 ns | 0.639 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |           |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 423.33 ns | 18.113 ns | 0.993 ns |  0.99 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  48.36 ns |  0.350 ns | 0.019 ns |  0.11 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 428.86 ns | 12.304 ns | 0.674 ns |  1.00 |         - |          NA |
