```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean       | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-----------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| SetContext              | 190.781 ns |  32.8179 ns |  1.7989 ns |  1.00 |    0.00 | 0.0451 |     344 B |        1.00 |
| GetContext              |   4.698 ns |   0.5234 ns |  0.0287 ns |  0.02 |    0.00 |      - |         - |        0.00 |
| SetAndGetContext        | 202.852 ns |  19.7517 ns |  1.0827 ns |  1.06 |    0.01 | 0.0672 |     344 B |        1.00 |
| SetTenantChangedContext | 188.736 ns |   1.1062 ns |  0.0606 ns |  0.99 |    0.01 | 0.0451 |     344 B |        1.00 |
| SetGetAcrossAwait       | 891.131 ns | 756.9355 ns | 41.4902 ns |  4.67 |    0.19 | 0.0887 |     448 B |        1.30 |
| CreateNewAccessor       |   6.606 ns |   0.4155 ns |  0.0228 ns |  0.03 |    0.00 | 0.0024 |      24 B |        0.07 |
