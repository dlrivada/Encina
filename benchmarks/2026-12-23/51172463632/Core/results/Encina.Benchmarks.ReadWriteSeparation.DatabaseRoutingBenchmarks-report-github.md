```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.71 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 8,228.3 ns | 182,044.8 ns | 9,978.49 ns | 2,831.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   212.3 ns |     665.9 ns |    36.50 ns |   212.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 7,265.3 ns | 163,988.3 ns | 8,988.75 ns | 2,280.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   310.3 ns |     802.8 ns |    44.00 ns |   311.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   239.0 ns |   1,031.9 ns |    56.56 ns |   266.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   260.3 ns |     976.4 ns |    53.52 ns |   233.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   280.0 ns |   1,126.2 ns |    61.73 ns |   299.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 6,240.3 ns | 132,116.9 ns | 7,241.77 ns | 2,346.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,828.3 ns |  83,120.1 ns | 4,556.09 ns | 2,647.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,171.3 ns |  80,799.8 ns | 4,428.91 ns | 2,120.0 ns |      96 B |
