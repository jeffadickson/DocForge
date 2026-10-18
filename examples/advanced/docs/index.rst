.. _home:

Advanced example
================

This fixture uses supported native constructs; it is not the real-manual acceptance corpus.

.. tab-set::

   .. tab-item:: Native

      Build without Python.

   .. tab-item:: Migration

      Enable an explicitly locked Sphinx environment for whole-build bridge mode.

.. mermaid::
   :caption: Build flow, readable source fallback

   graph LR; Source-->Model-->Site

.. code-block:: csharp
   :caption: Example call

   await builder.BuildAsync(configuration);

.. code-annotations::

   The build reads captured inputs.
   Publication occurs after policy checks.

See :doc:`guide.md`.
