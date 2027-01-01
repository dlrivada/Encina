```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 690.44 ns |   6.515 ns | 3.877 ns |  1.03 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  51.71 ns |   0.146 ns | 0.087 ns |  0.08 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 671.25 ns |   3.453 ns | 1.806 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |            |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 666.12 ns |  48.806 ns | 2.675 ns |  0.97 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  51.44 ns |   0.347 ns | 0.019 ns |  0.07 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 688.67 ns | 133.480 ns | 7.316 ns |  1.00 |         - |          NA |
