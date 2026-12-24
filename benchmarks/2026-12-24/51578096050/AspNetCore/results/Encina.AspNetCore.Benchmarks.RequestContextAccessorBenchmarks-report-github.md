```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| SetContext              |   245.422 ns |  32.7952 ns |  1.7976 ns |  1.00 |    0.00 | 0.0448 |     344 B |        1.00 |
| GetContext              |     5.698 ns |   0.5959 ns |  0.0327 ns |  0.02 |    0.00 |      - |         - |        0.00 |
| SetAndGetContext        |   246.612 ns | 104.3063 ns |  5.7174 ns |  1.00 |    0.02 | 0.0453 |     344 B |        1.00 |
| SetTenantChangedContext |   230.729 ns |  17.2583 ns |  0.9460 ns |  0.94 |    0.01 | 0.0451 |     344 B |        1.00 |
| SetGetAcrossAwait       | 1,144.035 ns | 492.3190 ns | 26.9857 ns |  4.66 |    0.10 | 0.0439 |     448 B |        1.30 |
| CreateNewAccessor       |     7.900 ns |   1.5121 ns |  0.0829 ns |  0.03 |    0.00 | 0.0024 |      24 B |        0.07 |
