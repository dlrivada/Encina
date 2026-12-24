```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| SetContext              | 182.153 ns | 17.7657 ns | 0.9738 ns |  1.00 |    0.00 | 0.0453 |     344 B |        1.00 |
| GetContext              |   4.922 ns |  0.2239 ns | 0.0123 ns |  0.03 |    0.00 |      - |         - |        0.00 |
| SetAndGetContext        | 194.273 ns | 54.2587 ns | 2.9741 ns |  1.07 |    0.01 | 0.0672 |     344 B |        1.00 |
| SetTenantChangedContext | 184.219 ns | 10.0531 ns | 0.5510 ns |  1.01 |    0.01 | 0.0451 |     344 B |        1.00 |
| SetGetAcrossAwait       | 828.807 ns | 86.2508 ns | 4.7277 ns |  4.55 |    0.03 | 0.0887 |     448 B |        1.30 |
| CreateNewAccessor       |   6.305 ns |  0.6411 ns | 0.0351 ns |  0.03 |    0.00 | 0.0032 |      24 B |        0.07 |
