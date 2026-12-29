```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev     | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|-----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| SetContext              |   231.709 ns |     3.3652 ns |  0.1845 ns |  1.00 |    0.00 | 0.0451 |      - |      - |     344 B |        1.00 |
| GetContext              |     6.579 ns |     0.4149 ns |  0.0227 ns |  0.03 |    0.00 |      - |      - |      - |         - |        0.00 |
| SetAndGetContext        |   258.531 ns |     7.2641 ns |  0.3982 ns |  1.12 |    0.00 | 0.0424 | 0.0014 | 0.0014 |     344 B |        1.00 |
| SetTenantChangedContext |   235.064 ns |     4.2646 ns |  0.2338 ns |  1.01 |    0.00 | 0.0653 | 0.0002 | 0.0002 |     344 B |        1.00 |
| SetGetAcrossAwait       | 1,170.337 ns | 1,288.0861 ns | 70.6043 ns |  5.05 |    0.26 | 0.0591 |      - |      - |     448 B |        1.30 |
| CreateNewAccessor       |     7.444 ns |     0.4590 ns |  0.0252 ns |  0.03 |    0.00 | 0.0031 |      - |      - |      24 B |        0.07 |
