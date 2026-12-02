```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.06 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 532.82 ns |  5.164 ns | 3.416 ns |  0.98 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  55.13 ns |  0.430 ns | 0.284 ns |  0.10 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 541.04 ns |  5.208 ns | 3.445 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |           |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 532.05 ns | 74.983 ns | 4.110 ns |  0.98 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  54.47 ns |  8.127 ns | 0.445 ns |  0.10 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 540.21 ns | 80.890 ns | 4.434 ns |  1.00 |         - |          NA |
