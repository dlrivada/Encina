```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean       | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-----------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| SetContext              | 172.809 ns |  20.0205 ns |  1.0974 ns |  1.00 |    0.00 | 0.0451 |     344 B |        1.00 |
| GetContext              |   4.675 ns |   0.0274 ns |  0.0015 ns |  0.03 |    0.00 |      - |         - |        0.00 |
| SetAndGetContext        | 188.331 ns |  59.7553 ns |  3.2754 ns |  1.09 |    0.02 | 0.0453 |     344 B |        1.00 |
| SetTenantChangedContext | 174.011 ns |  26.8758 ns |  1.4732 ns |  1.01 |    0.01 | 0.0451 |     344 B |        1.00 |
| SetGetAcrossAwait       | 849.842 ns | 300.2263 ns | 16.4564 ns |  4.92 |    0.09 | 0.0887 |     448 B |        1.30 |
| CreateNewAccessor       |   6.238 ns |   1.7441 ns |  0.0956 ns |  0.04 |    0.00 | 0.0028 |      24 B |        0.07 |
