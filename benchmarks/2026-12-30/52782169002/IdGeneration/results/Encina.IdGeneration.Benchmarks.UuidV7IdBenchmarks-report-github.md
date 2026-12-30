```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 660.80 ns |   4.530 ns |  2.696 ns |  0.94 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  51.55 ns |   0.247 ns |  0.164 ns |  0.07 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 699.32 ns |   5.527 ns |  3.656 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |            |           |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 669.74 ns |  17.238 ns |  0.945 ns |  0.99 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  51.54 ns |   1.769 ns |  0.097 ns |  0.08 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 677.22 ns | 193.085 ns | 10.584 ns |  1.00 |         - |          NA |
