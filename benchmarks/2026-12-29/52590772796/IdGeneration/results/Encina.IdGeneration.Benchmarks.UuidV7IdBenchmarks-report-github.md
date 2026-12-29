```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.63 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|----------:|------------:|
| Generate_GetValue  | Job-YFEFPZ | 10             | Default     | 428.10 ns |  1.178 ns | 0.779 ns |  0.99 |         - |          NA |
| NewGuid_Comparison | Job-YFEFPZ | 10             | Default     |  48.84 ns |  0.084 ns | 0.050 ns |  0.11 |         - |          NA |
| Generate           | Job-YFEFPZ | 10             | Default     | 430.40 ns |  3.399 ns | 2.248 ns |  1.00 |         - |          NA |
|                    |            |                |             |           |           |          |       |           |             |
| Generate_GetValue  | ShortRun   | 3              | 1           | 427.05 ns | 17.834 ns | 0.978 ns |  1.00 |         - |          NA |
| NewGuid_Comparison | ShortRun   | 3              | 1           |  48.95 ns |  0.245 ns | 0.013 ns |  0.11 |         - |          NA |
| Generate           | ShortRun   | 3              | 1           | 428.41 ns | 18.085 ns | 0.991 ns |  1.00 |         - |          NA |
