```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|------------------------ |-------------:|------------:|-----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| SetContext              |   253.094 ns | 202.9954 ns | 11.1269 ns |  1.00 |    0.00 | 0.0348 | 0.0010 | 0.0010 |     344 B |        1.00 |
| GetContext              |     6.010 ns |   1.1670 ns |  0.0640 ns |  0.02 |    0.00 |      - |      - |      - |         - |        0.00 |
| SetAndGetContext        |   264.852 ns |  10.6808 ns |  0.5855 ns |  1.05 |    0.04 | 0.0453 |      - |      - |     344 B |        1.00 |
| SetTenantChangedContext |   261.449 ns |  88.1456 ns |  4.8316 ns |  1.03 |    0.04 | 0.0420 | 0.0005 | 0.0005 |     344 B |        1.00 |
| SetGetAcrossAwait       | 1,107.584 ns | 200.8622 ns | 11.0099 ns |  4.38 |    0.17 | 0.0439 |      - |      - |     448 B |        1.30 |
| CreateNewAccessor       |     7.273 ns |   0.8434 ns |  0.0462 ns |  0.03 |    0.00 | 0.0023 |      - |      - |      24 B |        0.07 |
