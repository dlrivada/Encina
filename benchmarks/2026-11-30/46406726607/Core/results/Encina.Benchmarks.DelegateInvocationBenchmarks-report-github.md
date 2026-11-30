```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     34.95 ns |     4.948 ns |   0.271 ns |     1.60 |    0.01 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     21.81 ns |     1.408 ns |   0.077 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 54,505.75 ns | 8,980.447 ns | 492.249 ns | 2,498.84 |   20.99 | 0.3052 | 0.2441 |    5287 B |       47.21 |
| GenericTypeConstruction |    103.30 ns |    13.731 ns |   0.753 ns |     4.74 |    0.03 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     65.98 ns |     6.884 ns |   0.377 ns |     3.02 |    0.02 | 0.0105 |      - |     176 B |        1.57 |
