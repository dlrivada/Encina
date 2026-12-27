```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.98 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                  | Mean         | Error      | StdDev     | Median       | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-----------:|-----------:|-------------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| SetContext              |   337.852 ns | 22.0629 ns | 32.3395 ns |   313.707 ns |  1.00 |    0.00 | 0.0339 |      - |      - |     344 B |        1.00 |
| GetContext              |     6.020 ns |  0.0410 ns |  0.0601 ns |     5.987 ns |  0.02 |    0.00 |      - |      - |      - |         - |        0.00 |
| SetAndGetContext        |   330.179 ns | 14.7099 ns | 22.0171 ns |   334.286 ns |  0.99 |    0.11 | 0.0448 |      - |      - |     344 B |        1.00 |
| SetTenantChangedContext |   303.438 ns |  7.6836 ns | 11.2625 ns |   301.518 ns |  0.91 |    0.09 | 0.0339 |      - |      - |     344 B |        1.00 |
| SetGetAcrossAwait       | 1,139.749 ns | 23.4251 ns | 33.5956 ns | 1,145.401 ns |  3.40 |    0.33 | 0.0477 | 0.0019 | 0.0019 |     448 B |        1.30 |
| CreateNewAccessor       |     8.105 ns |  0.3029 ns |  0.4440 ns |     8.314 ns |  0.02 |    0.00 | 0.0030 |      - |      - |      24 B |        0.07 |
