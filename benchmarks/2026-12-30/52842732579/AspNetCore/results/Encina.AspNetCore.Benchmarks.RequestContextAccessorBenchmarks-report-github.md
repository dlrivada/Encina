```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean       | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-----------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| SetContext              | 177.592 ns |  23.1797 ns |  1.2706 ns |  1.00 |    0.00 | 0.0451 |     344 B |        1.00 |
| GetContext              |   4.688 ns |   0.2100 ns |  0.0115 ns |  0.03 |    0.00 |      - |         - |        0.00 |
| SetAndGetContext        | 191.323 ns |  19.8189 ns |  1.0863 ns |  1.08 |    0.01 | 0.0453 |     344 B |        1.00 |
| SetTenantChangedContext | 186.375 ns |  21.9470 ns |  1.2030 ns |  1.05 |    0.01 | 0.0451 |     344 B |        1.00 |
| SetGetAcrossAwait       | 840.837 ns | 230.2899 ns | 12.6230 ns |  4.73 |    0.07 | 0.0877 |     448 B |        1.30 |
| CreateNewAccessor       |   6.192 ns |   1.0470 ns |  0.0574 ns |  0.03 |    0.00 | 0.0024 |      24 B |        0.07 |
